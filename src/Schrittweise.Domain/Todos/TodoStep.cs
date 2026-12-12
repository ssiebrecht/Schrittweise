using Schrittweise.Domain.Common;

namespace Schrittweise.Domain.Todos;

public sealed class TodoStep(StepId id, string title, int? durationMinutes, StepState state) : Entity<StepId>(id)
{
    public string Title { get; private set; } = title;

    /// <summary>Only needed when the TODO uses the step-by-step focus timer.</summary>
    public int? DurationMinutes { get; private set; } = durationMinutes;

    public StepState State { get; internal set; } = state;

    public bool IsDone => State == StepState.Done;

    internal void Change(string title, int? durationMinutes)
    {
        Title = title;
        DurationMinutes = durationMinutes;
    }
}
