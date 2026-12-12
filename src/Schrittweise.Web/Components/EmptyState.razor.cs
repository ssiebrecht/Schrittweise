using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Centered hint when a list is empty, e.g. "Noch keine Routinen".</summary>
public partial class EmptyState
{
    [Parameter]
    public IconName Icon { get; set; } = IconName.Repeat;

    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter, EditorRequired]
    public string Text { get; set; } = "";
}
