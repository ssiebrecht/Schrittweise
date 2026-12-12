using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Large title of the two main screens with a small line above it and the settings gear.</summary>
public partial class TitleHeader
{
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter]
    public string? Subtitle { get; set; }
}
