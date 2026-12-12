using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>"Routine" / "TODO" / "Fokus-Timer" in teal above the name.</summary>
public partial class DetailHeader
{
    [Parameter]
    public string? Overline { get; set; }

    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>26 px instead of 30 px, used on the focus timer.</summary>
    [Parameter]
    public bool Compact { get; set; }
}
