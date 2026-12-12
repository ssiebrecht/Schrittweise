using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>The small status circle in front of a step in the focus timer.</summary>
public partial class StepMarker
{
    [Parameter, EditorRequired]
    public FocusStepRow Row { get; set; } = default!;

    [Parameter]
    public bool Paused { get; set; }
}
