using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>A step with a round check button, used on detail screens and in the Pomodoro checklist.</summary>
public partial class StepCheckRow
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter]
    public StepState State { get; set; }

    /// <summary>Right-aligned extra text, e.g. "5 Min".</summary>
    [Parameter]
    public string? Meta { get; set; }

    /// <summary>The slimmer rows of the Pomodoro screen.</summary>
    [Parameter]
    public bool Compact { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback OnToggle { get; set; }

    private bool IsDone => State == StepState.Done;

    private bool IsSkipped => State == StepState.Skipped;

    private string AriaLabel => State switch
    {
        StepState.Done => $"{Title}: erledigt",
        StepState.Skipped => $"{Title}: heute ausgelassen",
        _ => $"{Title}: offen",
    };
}
