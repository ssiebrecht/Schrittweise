using ErrorOr;

namespace Schrittweise.Domain.Focus;

public static class FocusErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Focus.NotFound", "Es läuft gerade kein Fokus-Timer.");

    public static readonly Error WrongMode =
        Error.Conflict("Focus.Mode", "Das geht mit diesem Fokus-Timer nicht.");

    public static readonly Error NotInBreak =
        Error.Conflict("Focus.Phase", "Gerade ist keine Pause.");

    public static readonly Error Finished =
        Error.Conflict("Focus.Finished", "Dieser Fokus-Timer ist schon beendet.");

    public static readonly Error StepsOpen =
        Error.Conflict("Focus.Steps.Open", "Es sind noch Schritte offen.");

    public static readonly Error NoOpenSteps =
        Error.Conflict("Focus.Steps", "Alle Schritte sind schon erledigt.");
}
