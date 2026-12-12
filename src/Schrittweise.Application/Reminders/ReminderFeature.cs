using MediatR;
using Schrittweise.Application.Common;

namespace Schrittweise.Application.Reminders;

/// <summary>A routine whose time has come, as shown in a reminder.</summary>
public sealed record DueReminder(
    Guid RoutineId,
    DateOnly Date,
    string Name,
    string Time,
    string FirstStep,
    int StepCount,
    int TotalMinutes)
{
    /// <summary>"Erster Schritt: Essen warm machen. 4 Schritte, etwa 37 Minuten."</summary>
    public string Body => $"Erster Schritt: {FirstStep}. {German.Steps(StepCount)}, etwa {TotalMinutes} Minuten.";
}

/// <summary>Routines that want a reminder now: due within the last hour, not done or skipped.</summary>
public sealed record GetDueRemindersQuery : IRequest<IReadOnlyList<DueReminder>>;

internal sealed class GetDueRemindersHandler(IRoutineRepository routines, ISettingsRepository settings, TimeProvider time)
    : IRequestHandler<GetDueRemindersQuery, IReadOnlyList<DueReminder>>
{
    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    public async Task<IReadOnlyList<DueReminder>> Handle(GetDueRemindersQuery request, CancellationToken cancellationToken)
    {
        if (!(await settings.GetAsync(cancellationToken)).RemindersEnabled)
        {
            return [];
        }

        var today = time.Today();
        var now = time.TimeOfDay();

        return (await routines.GetAllAsync(cancellationToken))
            .Where(r => !r.IsDeleted && r.RemindAtTime && r.IsScheduledOn(today))
            .Where(r => !r.IsSkippedOn(today) && !r.GetProgress(today).IsComplete)
            .Where(r => r.Schedule.Time <= now && now - r.Schedule.Time < Window)
            .OrderBy(r => r.Schedule.Time)
            .Select(r => new DueReminder(
                r.Id.Value,
                today,
                r.Name,
                German.Time(r.Schedule.Time),
                (r.FirstOpenStep(today) ?? r.Steps[0]).Title,
                r.Steps.Count,
                r.TotalMinutes))
            .ToList();
    }
}
