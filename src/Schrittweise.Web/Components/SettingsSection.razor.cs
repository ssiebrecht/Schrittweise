using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>A small grey heading above a white, rounded group of rows.</summary>
public partial class SettingsSection
{
    [Parameter]
    public string? Title { get; set; }

    /// <summary>E.g. "radiogroup" for a list of choices.</summary>
    [Parameter]
    public string? Role { get; set; }

    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
