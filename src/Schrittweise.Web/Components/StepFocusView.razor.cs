using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Focus timer "Schritt für Schritt": one step at a time, each with its own time.</summary>
public partial class StepFocusView
{
    [Parameter, EditorRequired]
    public FocusState State { get; set; } = default!;

    [Parameter]
    public EventCallback OnComplete { get; set; }

    [Parameter]
    public EventCallback OnPause { get; set; }

    [Parameter]
    public EventCallback OnResume { get; set; }

    /// <summary>"Später weiter": stays paused and leaves the timer.</summary>
    [Parameter]
    public EventCallback OnLater { get; set; }

    [Parameter]
    public EventCallback OnExtend { get; set; }

    [Parameter]
    public EventCallback OnSkip { get; set; }

    [Parameter]
    public EventCallback<Guid> OnSelect { get; set; }

    private string SkipLabel => State.Target.Kind == FocusTargetKind.Routine
        ? "Diesen Schritt heute überspringen"
        : "Diesen Schritt überspringen und später machen";

    private string RingLabel
    {
        get
        {
            var total = German.Spoken(State.Duration);
            if (State.IsPaused)
            {
                return $"Pausiert bei {German.Spoken(State.Remaining)} von {total}";
            }

            return State.IsOvertime
                ? $"Zeit ist um. {German.Spoken(State.Overtime, roundUp: false)} über den geplanten {total}"
                : $"Noch {German.Spoken(State.Remaining)} von {total}";
        }
    }

    private static string RowMeta(FocusStepRow row) =>
        row.State == StepState.Skipped ? "ausgelassen" : row.Minutes is { } m ? German.Minutes(m) : "";

    private static string RowLabel(FocusStepRow row)
    {
        var status = row.IsCurrent
            ? "läuft gerade"
            : row.State switch
            {
                StepState.Done => "erledigt",
                StepState.Skipped => "ausgelassen",
                _ => "offen",
            };

        var minutes = row.Minutes is { } m ? $", {(m == 1 ? "1 Minute" : $"{m} Minuten")}" : "";
        return $"{row.Title}{minutes}, {status}";
    }
}
