using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Schrittweise.Web.Components;

/// <summary>
/// One row of a settings group: a link with value and chevron (<see cref="Href"/>),
/// a choice (<see cref="Role"/> "radio") or free content.
/// </summary>
public partial class SettingsRow
{
    [Parameter]
    public string? Href { get; set; }

    [Parameter]
    public string? Role { get; set; }

    [Parameter]
    public string Label { get; set; } = "";

    [Parameter]
    public string? Value { get; set; }

    /// <summary>Second line of a choice, e.g. "Folgt der Schriftgröße deines Browsers.".</summary>
    [Parameter]
    public string? Note { get; set; }

    [Parameter]
    public bool Checked { get; set; }

    /// <summary>Teal bold text for an action row.</summary>
    [Parameter]
    public bool Accent { get; set; }

    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
