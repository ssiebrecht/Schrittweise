using ErrorOr;
using Schrittweise.Domain.Common;

namespace Schrittweise.Domain.Routines;

/// <summary>
/// A recurring sequence of steps with a time of day and weekdays.
/// Tracks per-day progress (done/skipped steps, skipped days).
/// </summary>
public sealed class Routine : AggregateRoot<RoutineId>
{
    private readonly List<RoutineStep> _steps;
    private readonly Dictionary<DateOnly, RoutineDay> _days;

    private Routine(
        RoutineId id,
        string name,
        Schedule schedule,
        bool remindAtTime,
        FocusMode focusMode,
        List<RoutineStep> steps,
        Dictionary<DateOnly, RoutineDay> days,
        DateTimeOffset? deletedAt)
        : base(id)
    {
        Name = name;
        Schedule = schedule;
        RemindAtTime = remindAtTime;
        FocusMode = focusMode;
        _steps = steps;
        _days = days;
        DeletedAt = deletedAt;
    }

    public string Name { get; private set; }

    public Schedule Schedule { get; private set; }

    public bool RemindAtTime { get; private set; }

    public FocusMode FocusMode { get; private set; }

    public IReadOnlyList<RoutineStep> Steps => _steps;

    public IReadOnlyCollection<RoutineDay> Days => _days.Values;

    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    public int TotalMinutes => _steps.Sum(s => s.DurationMinutes);

    public static ErrorOr<Routine> Create(
        string name,
        TimeOnly? time,
        IEnumerable<DayOfWeek> days,
        bool remindAtTime,
        FocusMode focusMode,
        IReadOnlyList<StepDraft> steps)
    {
        var validated = Validate(name, time, days, steps);
        if (validated.IsError)
        {
            return validated.Errors;
        }

        var (normalizedName, schedule) = validated.Value;
        var stepEntities = steps
            .Select(s => new RoutineStep(StepId.New(), s.Title.Trim(), s.DurationMinutes!.Value))
            .ToList();

        return new Routine(RoutineId.New(), normalizedName, schedule, remindAtTime, focusMode, stepEntities, [], null);
    }

    /// <summary>Rebuilds a routine from storage without validation.</summary>
    internal static Routine Rehydrate(
        RoutineId id,
        string name,
        Schedule schedule,
        bool remindAtTime,
        FocusMode focusMode,
        IEnumerable<RoutineStep> steps,
        IEnumerable<RoutineDay> days,
        DateTimeOffset? deletedAt) =>
        new(id, name, schedule, remindAtTime, focusMode, steps.ToList(), days.ToDictionary(d => d.Date), deletedAt);

    public ErrorOr<Updated> Update(
        string name,
        TimeOnly? time,
        IEnumerable<DayOfWeek> days,
        bool remindAtTime,
        FocusMode focusMode,
        IReadOnlyList<StepDraft> steps)
    {
        if (IsDeleted)
        {
            return RoutineErrors.AlreadyDeleted;
        }

        var validated = Validate(name, time, days, steps);
        if (validated.IsError)
        {
            return validated.Errors;
        }

        var (normalizedName, schedule) = validated.Value;
        var existing = _steps.ToDictionary(s => s.Id);
        var newSteps = new List<RoutineStep>(steps.Count);
        foreach (var draft in steps)
        {
            var title = draft.Title.Trim();
            var minutes = draft.DurationMinutes!.Value;
            if (draft.Id is { } id && existing.Remove(id, out var step))
            {
                step.Change(title, minutes);
                newSteps.Add(step);
            }
            else
            {
                newSteps.Add(new RoutineStep(StepId.New(), title, minutes));
            }
        }

        Name = normalizedName;
        Schedule = schedule;
        RemindAtTime = remindAtTime;
        FocusMode = focusMode;
        _steps.Clear();
        _steps.AddRange(newSteps);

        var keep = _steps.Select(s => s.Id).ToHashSet();
        foreach (var day in _days.Values)
        {
            day.RemoveStepsExcept(keep);
        }

        return Result.Updated;
    }

    public ErrorOr<Deleted> Delete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return RoutineErrors.AlreadyDeleted;
        }

        DeletedAt = now;
        return Result.Deleted;
    }

    public void Restore() => DeletedAt = null;

    public bool IsScheduledOn(DateOnly date) => Schedule.IsOn(date);

    public DateOnly? NextScheduledDate(DateOnly after)
    {
        for (var i = 1; i <= 7; i++)
        {
            var candidate = after.AddDays(i);
            if (IsScheduledOn(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    public bool IsSkippedOn(DateOnly date) => _days.TryGetValue(date, out var day) && day.IsSkipped;

    public StepState GetStepState(DateOnly date, StepId stepId) =>
        _days.TryGetValue(date, out var day) ? day.GetState(stepId) : StepState.Open;

    public StepProgress GetProgress(DateOnly date)
    {
        var done = 0;
        var skipped = 0;
        foreach (var step in _steps)
        {
            switch (GetStepState(date, step.Id))
            {
                case StepState.Done:
                    done++;
                    break;
                case StepState.Skipped:
                    skipped++;
                    break;
            }
        }

        return new StepProgress(_steps.Count, done, skipped);
    }

    public RoutineStep? FirstOpenStep(DateOnly date) =>
        _steps.FirstOrDefault(s => GetStepState(date, s.Id) == StepState.Open);

    /// <summary>Next open step after <paramref name="current"/>, wrapping around to the start.</summary>
    public RoutineStep? NextOpenStepAfter(DateOnly date, StepId current)
    {
        var index = _steps.FindIndex(s => s.Id == current);
        for (var i = 1; i <= _steps.Count; i++)
        {
            var step = _steps[(index + i + _steps.Count) % _steps.Count];
            if (GetStepState(date, step.Id) == StepState.Open)
            {
                return step;
            }
        }

        return null;
    }

    public RoutineStep? FindStep(StepId stepId) => _steps.Find(s => s.Id == stepId);

    public ErrorOr<Success> SkipDay(DateOnly date)
    {
        if (IsDeleted)
        {
            return RoutineErrors.AlreadyDeleted;
        }

        if (!IsScheduledOn(date))
        {
            return RoutineErrors.NotScheduledOnDay;
        }

        GetOrCreateDay(date).IsSkipped = true;
        return Result.Success;
    }

    public ErrorOr<Success> UndoSkipDay(DateOnly date)
    {
        if (_days.TryGetValue(date, out var day))
        {
            day.IsSkipped = false;
            CleanUp(date);
        }

        return Result.Success;
    }

    /// <summary>Open or skipped becomes done; done becomes open again.</summary>
    public ErrorOr<StepState> ToggleStep(DateOnly date, StepId stepId)
    {
        var next = GetStepState(date, stepId) == StepState.Done ? StepState.Open : StepState.Done;
        return SetStepState(date, stepId, next).Then(_ => next);
    }

    public ErrorOr<Success> MarkStepDone(DateOnly date, StepId stepId) => SetStepState(date, stepId, StepState.Done);

    public ErrorOr<Success> SkipStep(DateOnly date, StepId stepId) => SetStepState(date, stepId, StepState.Skipped);

    public ErrorOr<Success> ReopenStep(DateOnly date, StepId stepId) => SetStepState(date, stepId, StepState.Open);

    public void PruneDaysBefore(DateOnly date)
    {
        foreach (var key in _days.Keys.Where(d => d < date).ToList())
        {
            _days.Remove(key);
        }
    }

    private ErrorOr<Success> SetStepState(DateOnly date, StepId stepId, StepState state)
    {
        if (IsDeleted)
        {
            return RoutineErrors.AlreadyDeleted;
        }

        if (FindStep(stepId) is null)
        {
            return RoutineErrors.StepNotFound;
        }

        var day = GetOrCreateDay(date);
        day.SetState(stepId, state);

        // Working on a skipped day means the user does it after all.
        if (state != StepState.Open)
        {
            day.IsSkipped = false;
        }

        CleanUp(date);
        return Result.Success;
    }

    private RoutineDay GetOrCreateDay(DateOnly date)
    {
        if (!_days.TryGetValue(date, out var day))
        {
            day = new RoutineDay(date, false, []);
            _days[date] = day;
        }

        return day;
    }

    private void CleanUp(DateOnly date)
    {
        if (_days.TryGetValue(date, out var day) && day.IsEmpty)
        {
            _days.Remove(date);
        }
    }

    private static ErrorOr<(string Name, Schedule Schedule)> Validate(
        string name,
        TimeOnly? time,
        IEnumerable<DayOfWeek> days,
        IReadOnlyList<StepDraft> steps)
    {
        var errors = new List<Error>();
        var normalizedName = StepRules.NormalizeName(name);
        StepRules.ValidateName(RoutineErrors.Aggregate, normalizedName, RoutineErrors.NameRequiredMessage, errors);

        ErrorOr<Schedule> schedule = RoutineErrors.TimeRequired;
        if (time is null)
        {
            errors.Add(RoutineErrors.TimeRequired);
            if (!days.Any())
            {
                errors.Add(RoutineErrors.NoWeekdays);
            }
        }
        else
        {
            schedule = Schedule.Create(time.Value, days);
            if (schedule.IsError)
            {
                errors.AddRange(schedule.Errors);
            }
        }

        StepRules.ValidateSteps(RoutineErrors.Aggregate, steps, durationRequired: true, errors);

        return errors.Count > 0 ? errors : (normalizedName, schedule.Value);
    }
}
