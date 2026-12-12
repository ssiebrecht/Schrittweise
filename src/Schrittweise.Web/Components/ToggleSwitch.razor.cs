using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>An on/off switch. The visible label lives next to it and is referenced by id.</summary>
public partial class ToggleSwitch
{
    [Parameter]
    public bool Checked { get; set; }

    [Parameter]
    public EventCallback<bool> CheckedChanged { get; set; }

    [Parameter, EditorRequired]
    public string LabelId { get; set; } = "";

    private Task ToggleAsync() => CheckedChanged.InvokeAsync(!Checked);
}
