using Schrittweise.Domain.Common;

namespace Schrittweise.Domain.Routines;

public sealed class RoutineStep(StepId id, string title, int durationMinutes) : Entity<StepId>(id)
{
    public string Title { get; private set; } = title;

    public int DurationMinutes { get; private set; } = durationMinutes;

    public TimeSpan Duration => TimeSpan.FromMinutes(DurationMinutes);

    internal void Change(string title, int durationMinutes)
    {
        Title = title;
        DurationMinutes = durationMinutes;
    }
}
