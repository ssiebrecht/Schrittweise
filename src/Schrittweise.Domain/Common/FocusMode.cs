namespace Schrittweise.Domain.Common;

/// <summary>How the focus timer works for a routine or a TODO.</summary>
public enum FocusMode
{
    /// <summary>One timer for the whole thing: focus phases and breaks.</summary>
    Pomodoro,

    /// <summary>Every step gets its own time.</summary>
    StepByStep,
}

/// <summary>Status of a single step (per day for routines, once for TODOs).</summary>
public enum StepState
{
    Open,
    Done,
    Skipped,
}

/// <summary>Progress of a routine (on one day) or a TODO at a glance.</summary>
public readonly record struct StepProgress(int Total, int Done, int Skipped)
{
    public int Resolved => Done + Skipped;

    public bool IsComplete => Total > 0 && Resolved >= Total;

    public bool HasStarted => Resolved > 0;
}

/// <summary>Input for creating or updating steps. <see cref="Id"/> is null for new steps.</summary>
public sealed record StepDraft(StepId? Id, string Title, int? DurationMinutes);
