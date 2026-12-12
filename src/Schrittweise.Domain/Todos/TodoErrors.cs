using ErrorOr;

namespace Schrittweise.Domain.Todos;

public static class TodoErrors
{
    public const string Aggregate = "Todo";

    public static readonly Error NotFound =
        Error.NotFound("Todo.NotFound", "Dieses TODO gibt es nicht mehr.");

    public static readonly Error StepNotFound =
        Error.NotFound("Todo.Steps.NotFound", "Diesen Schritt gibt es nicht mehr.");

    public static readonly Error AlreadyDeleted =
        Error.Conflict("Todo.Deleted", "Dieses TODO wurde gelöscht.");

    public static readonly Error AlreadyCompleted =
        Error.Conflict("Todo.Completed", "Dieses TODO ist schon erledigt.");

    public static readonly Error StepsOpen =
        Error.Conflict("Todo.Steps.Open", "Es sind noch Schritte offen.");

    public const string NameRequiredMessage = "Gib dem TODO einen Namen.";
}
