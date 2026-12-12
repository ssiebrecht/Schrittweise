using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>The 44 px row with the back arrow and an optional action on the right ("Bearbeiten").</summary>
public partial class BackNav
{
    [Parameter]
    public string Href { get; set; } = "";

    /// <summary>Used instead of <see cref="Href"/> when going back needs work first (e.g. pausing a timer).</summary>
    [Parameter]
    public EventCallback OnBack { get; set; }

    /// <summary>Spoken name of the back arrow, e.g. "Zurück zu Heute".</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
