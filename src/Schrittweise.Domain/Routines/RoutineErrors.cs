using ErrorOr;

namespace Schrittweise.Domain.Routines;

public static class RoutineErrors
{
    public const string Aggregate = "Routine";

    public static readonly Error NotFound =
        Error.NotFound("Routine.NotFound", "Diese Routine gibt es nicht mehr.");

    public static readonly Error NoWeekdays =
        Error.Validation("Routine.Days.Empty", "Wähle mindestens einen Wochentag.");

    public static readonly Error TimeRequired =
        Error.Validation("Routine.Time.Required", "Gib eine Uhrzeit an.");

    public static readonly Error StepNotFound =
        Error.NotFound("Routine.Steps.NotFound", "Diesen Schritt gibt es nicht mehr.");

    public static readonly Error NotScheduledOnDay =
        Error.Conflict("Routine.Days.NotScheduled", "Diese Routine ist an diesem Tag nicht geplant.");

    public static readonly Error AlreadyDeleted =
        Error.Conflict("Routine.Deleted", "Diese Routine wurde gelöscht.");

    public const string NameRequiredMessage = "Gib der Routine einen Namen.";
}
