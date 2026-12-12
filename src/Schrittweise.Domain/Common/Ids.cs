namespace Schrittweise.Domain.Common;

public readonly record struct RoutineId(Guid Value)
{
    public static RoutineId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}

public readonly record struct TodoId(Guid Value)
{
    public static TodoId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}

public readonly record struct StepId(Guid Value)
{
    public static StepId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}
