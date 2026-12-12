using ErrorOr;
using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;

namespace Schrittweise.Application.Routines;

// ---------- Day overview (Heute) ----------

public enum TimelineStatus
{
    /// <summary>All steps done or skipped.</summary>
    Done,

    /// <summary>The latest routine whose time has come: "Jetzt".</summary>
    Current,

    /// <summary>An earlier routine that was not done: "offen".</summary>
    Missed,

    /// <summary>Later today.</summary>
    Upcoming,

    /// <summary>"Heute ausgelassen".</summary>
    Skipped,

    /// <summary>On another day: read-only.</summary>
    Planned,
}

public sealed record DayStripDay(DateOnly Date, string WeekdayShort, int Day, bool IsToday, bool IsSelected, string Label);

public sealed record TimelineEntry(
    Guid RoutineId,
    string Name,
    string Time,
    int TotalMinutes,
    int StepCount,
    int DoneCount,
    IReadOnlyList<StepState> StepStates,
    TimelineStatus Status,
    bool LineAbove,
    bool LineAboveActive,
    bool LineBelow,
    bool LineBelowActive);

public sealed record DayOverview(
    DateOnly Date,
    bool IsToday,
    string Title,
    string DateText,
    IReadOnlyList<DayStripDay> Days,
    IReadOnlyList<TimelineEntry> Entries,
    bool HasAnyRoutine);

/// <param name="Date">Null or a date outside the next 7 days means today.</param>
public sealed record GetDayOverviewQuery(DateOnly? Date = null) : IRequest<DayOverview>;

internal sealed class GetDayOverviewHandler(IRoutineRepository routines, TimeProvider time)
    : IRequestHandler<GetDayOverviewQuery, DayOverview>
{
    public const int DaysShown = 7;

    public async Task<DayOverview> Handle(GetDayOverviewQuery request, CancellationToken cancellationToken)
    {
        var today = time.Today();
        var date = request.Date is { } d && d >= today && d < today.AddDays(DaysShown) ? d : today;
        var isToday = date == today;

        var all = (await routines.GetAllAsync(cancellationToken)).Where(r => !r.IsDeleted).ToList();
        var scheduled = all
            .Where(r => r.IsScheduledOn(date))
            .OrderBy(r => r.Schedule.Time)
            .ThenBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var statuses = isToday
            ? TodayStatuses(scheduled, today, time.TimeOfDay())
            : scheduled.Select(_ => TimelineStatus.Planned).ToList();

        var entries = new List<TimelineEntry>(scheduled.Count);
        for (var i = 0; i < scheduled.Count; i++)
        {
            var routine = scheduled[i];
            var progress = routine.GetProgress(date);
            var status = statuses[i];
            var activeAbove = i > 0 && IsActiveLine(statuses[i - 1], status);
            var activeBelow = i < scheduled.Count - 1 && IsActiveLine(status, statuses[i + 1]);

            entries.Add(new TimelineEntry(
                routine.Id.Value,
                routine.Name,
                German.Time(routine.Schedule.Time),
                routine.TotalMinutes,
                routine.Steps.Count,
                progress.Done,
                routine.Steps.Select(s => routine.GetStepState(date, s.Id)).ToList(),
                status,
                LineAbove: i > 0,
                LineAboveActive: activeAbove,
                LineBelow: i < scheduled.Count - 1,
                LineBelowActive: activeBelow));
        }

        var title = German.RelativeDay(date, today);
        var dateText = title == German.DayName(date.DayOfWeek) ? German.DayAndMonth(date) : German.LongDate(date);

        var days = Enumerable.Range(0, DaysShown)
            .Select(offset =>
            {
                var day = today.AddDays(offset);
                var label = offset == 0 ? $"Heute, {German.LongDate(day)}" : German.LongDate(day);
                return new DayStripDay(day, German.DayShort(day.DayOfWeek), day.Day, offset == 0, day == date, label);
            })
            .ToList();

        return new DayOverview(date, isToday, title, dateText, days, entries, all.Count > 0);
    }

    /// <summary>Done → done or done → current is drawn in the primary color.</summary>
    private static bool IsActiveLine(TimelineStatus upper, TimelineStatus lower) =>
        upper == TimelineStatus.Done && lower is TimelineStatus.Done or TimelineStatus.Current;

    internal static List<TimelineStatus> TodayStatuses(IReadOnlyList<Routine> ordered, DateOnly today, TimeOnly now)
    {
        var result = new List<TimelineStatus>(ordered.Count);
        var currentIndex = -1;
        for (var i = 0; i < ordered.Count; i++)
        {
            var routine = ordered[i];
            if (routine.IsSkippedOn(today))
            {
                result.Add(TimelineStatus.Skipped);
            }
            else if (routine.GetProgress(today).IsComplete)
            {
                result.Add(TimelineStatus.Done);
            }
            else if (routine.Schedule.Time <= now)
            {
                // Temporarily missed; the latest one becomes "Jetzt" below.
                result.Add(TimelineStatus.Missed);
                currentIndex = i;
            }
            else
            {
                result.Add(TimelineStatus.Upcoming);
            }
        }

        if (currentIndex >= 0)
        {
            result[currentIndex] = TimelineStatus.Current;
        }

        return result;
    }
}

// ---------- All routines ----------

public sealed record RoutineListItem(Guid Id, string Name, string Time, string ScheduleText);

public sealed record RoutineList(IReadOnlyList<RoutineListItem> Today, IReadOnlyList<RoutineListItem> OtherDays);

public sealed record GetAllRoutinesQuery : IRequest<RoutineList>;

internal sealed class GetAllRoutinesHandler(IRoutineRepository routines, TimeProvider time)
    : IRequestHandler<GetAllRoutinesQuery, RoutineList>
{
    public async Task<RoutineList> Handle(GetAllRoutinesQuery request, CancellationToken cancellationToken)
    {
        var today = time.Today();
        var all = (await routines.GetAllAsync(cancellationToken))
            .Where(r => !r.IsDeleted)
            .OrderBy(r => r.Schedule.Time)
            .ThenBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        RoutineListItem ToItem(Routine r) =>
            new(r.Id.Value, r.Name, German.Time(r.Schedule.Time), German.ScheduleText(r.Schedule.Days));

        return new RoutineList(
            all.Where(r => r.IsScheduledOn(today)).Select(ToItem).ToList(),
            all.Where(r => !r.IsScheduledOn(today)).Select(ToItem).ToList());
    }
}

// ---------- Detail ----------

public sealed record WeekdayChip(DayOfWeek Day, string Short, string Name, bool IsActive);

public sealed record RoutineDetail(
    Guid Id,
    string Name,
    string Time,
    int TotalMinutes,
    IReadOnlyList<WeekdayChip> Weekdays,
    string ScheduleText,
    IReadOnlyList<StepItem> Steps,
    int DoneCount,
    bool IsScheduledToday,
    bool IsSkippedToday,
    bool IsCompleteToday,
    string NextTimeText,
    bool HasActiveFocus,
    FocusMode FocusMode);

public sealed record GetRoutineDetailQuery(Guid Id) : IRequest<ErrorOr<RoutineDetail>>;

internal sealed class GetRoutineDetailHandler(IRoutineRepository routines, IFocusSessionRepository sessions, TimeProvider time)
    : IRequestHandler<GetRoutineDetailQuery, ErrorOr<RoutineDetail>>
{
    public async Task<ErrorOr<RoutineDetail>> Handle(GetRoutineDetailQuery request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null || routine.IsDeleted)
        {
            return RoutineErrors.NotFound;
        }

        var today = time.Today();
        var progress = routine.GetProgress(today);
        var session = await sessions.GetAsync(FocusTarget.For(routine.Id), cancellationToken);

        return new RoutineDetail(
            routine.Id.Value,
            routine.Name,
            German.Time(routine.Schedule.Time),
            routine.TotalMinutes,
            German.Week
                .Select(d => new WeekdayChip(d, German.DayShort(d), German.DayName(d), routine.Schedule.Days.Contains(d)))
                .ToList(),
            German.ScheduleText(routine.Schedule.Days),
            routine.Steps
                .Select(s => new StepItem(s.Id.Value, s.Title, s.DurationMinutes, routine.GetStepState(today, s.Id)))
                .ToList(),
            progress.Done,
            routine.IsScheduledOn(today),
            routine.IsSkippedOn(today),
            progress.IsComplete,
            NextTimeText(routine, today),
            session is { IsFinished: false } && session.Date == today,
            routine.FocusMode);
    }

    /// <summary>"Am Montag ist sie wieder dran." / "Morgen ist sie wieder dran."</summary>
    private static string NextTimeText(Routine routine, DateOnly today)
    {
        var next = routine.NextScheduledDate(today);
        if (next is null)
        {
            return string.Empty;
        }

        return next.Value == today.AddDays(1)
            ? "Morgen ist sie wieder dran."
            : next.Value == today.AddDays(7)
                ? $"Nächsten {German.DayName(next.Value.DayOfWeek)} ist sie wieder dran."
                : $"Am {German.DayName(next.Value.DayOfWeek)} ist sie wieder dran.";
    }
}

// ---------- Edit form ----------

public sealed record RoutineForm(
    Guid? Id,
    string Name,
    TimeOnly? Time,
    IReadOnlyList<DayOfWeek> Days,
    bool RemindAtTime,
    FocusMode FocusMode,
    IReadOnlyList<StepInput> Steps);

public sealed record GetRoutineFormQuery(Guid Id) : IRequest<ErrorOr<RoutineForm>>;

internal sealed class GetRoutineFormHandler(IRoutineRepository routines)
    : IRequestHandler<GetRoutineFormQuery, ErrorOr<RoutineForm>>
{
    public async Task<ErrorOr<RoutineForm>> Handle(GetRoutineFormQuery request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null || routine.IsDeleted)
        {
            return RoutineErrors.NotFound;
        }

        return new RoutineForm(
            routine.Id.Value,
            routine.Name,
            routine.Schedule.Time,
            German.Week.Where(routine.Schedule.Days.Contains).ToList(),
            routine.RemindAtTime,
            routine.FocusMode,
            routine.Steps.Select(s => new StepInput(s.Id.Value, s.Title, s.DurationMinutes)).ToList());
    }
}

/// <param name="TemplateKey">Null for "Leer anfangen".</param>
public sealed record GetNewRoutineFormQuery(string? TemplateKey) : IRequest<RoutineForm>;

internal sealed class GetNewRoutineFormHandler : IRequestHandler<GetNewRoutineFormQuery, RoutineForm>
{
    public Task<RoutineForm> Handle(GetNewRoutineFormQuery request, CancellationToken cancellationToken)
    {
        var template = RoutineTemplates.Find(request.TemplateKey);
        var form = template is null
            ? new RoutineForm(null, string.Empty, null, [], true, RoutineTemplates.DefaultFocusMode, [new StepInput(null, string.Empty, null)])
            : new RoutineForm(null, template.Name, template.Time, template.Days, true, RoutineTemplates.DefaultFocusMode, template.Steps);

        return Task.FromResult(form);
    }
}

public sealed record RoutineTemplateItem(string Key, string Name, string Summary);

public sealed record GetRoutineTemplatesQuery : IRequest<IReadOnlyList<RoutineTemplateItem>>;

internal sealed class GetRoutineTemplatesHandler : IRequestHandler<GetRoutineTemplatesQuery, IReadOnlyList<RoutineTemplateItem>>
{
    public Task<IReadOnlyList<RoutineTemplateItem>> Handle(GetRoutineTemplatesQuery request, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RoutineTemplateItem>>(
            RoutineTemplates.Offered.Select(t => new RoutineTemplateItem(t.Key, t.Name, t.Summary)).ToList());
}
