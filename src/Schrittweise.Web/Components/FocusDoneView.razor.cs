using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>The "Geschafft." moment after the last step.</summary>
public partial class FocusDoneView
{
    [Parameter, EditorRequired]
    public FocusState State { get; set; } = default!;

    private string Summary
    {
        get
        {
            var total = State.Steps.Count;
            if (State.SkippedCount == 0)
            {
                return total == 1 ? "Der Schritt ist erledigt." : $"Alle {total} Schritte sind erledigt.";
            }

            return $"{State.DoneCount} von {total} {German.StepsDative(total)} erledigt, {State.SkippedCount} für heute ausgelassen.";
        }
    }
}
