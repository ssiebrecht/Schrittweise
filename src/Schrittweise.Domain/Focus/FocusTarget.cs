using Schrittweise.Domain.Common;

namespace Schrittweise.Domain.Focus;

public enum FocusTargetKind
{
    Routine,
    Todo,
}

public enum PomodoroPhase
{
    Focus,
    ShortBreak,
    LongBreak,
}

/// <summary>What a focus session works on. There is at most one session per target.</summary>
public readonly record struct FocusTarget(FocusTargetKind Kind, Guid Id)
{
    public static FocusTarget For(RoutineId id) => new(FocusTargetKind.Routine, id.Value);

    public static FocusTarget For(TodoId id) => new(FocusTargetKind.Todo, id.Value);
}
