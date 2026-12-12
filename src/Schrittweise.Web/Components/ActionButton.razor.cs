using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Schrittweise.Web.Components;

public enum ButtonVariant
{
    /// <summary>Filled teal: the one main action of a screen.</summary>
    Primary,

    /// <summary>Teal outline, e.g. "Neue Routine".</summary>
    Outline,

    /// <summary>Grey outline, e.g. "Pausieren", "Später weiter".</summary>
    Neutral,

    /// <summary>Teal text only, e.g. "Jetzt nicht".</summary>
    Text,
}

public enum ButtonSize
{
    /// <summary>56 px.</summary>
    Large,

    /// <summary>52 px.</summary>
    Medium,

    /// <summary>48 px.</summary>
    Small,

    /// <summary>44 px, the smallest touch target.</summary>
    Compact,
}

/// <summary>A button, or a link that looks like one when <see cref="Href"/> is set.</summary>
public partial class ActionButton
{
    [Parameter]
    public string? Href { get; set; }

    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;

    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Large;

    [Parameter]
    public IconName? Icon { get; set; }

    [Parameter]
    public int IconSize { get; set; } = 20;

    [Parameter]
    public double? IconStroke { get; set; }

    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Makes the button only as wide as its content instead of filling the row.</summary>
    [Parameter]
    public bool Inline { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Extra CSS classes, added to the button's own.</summary>
    [Parameter]
    public string? Class { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? Attributes { get; set; }

    private string CssClass =>
        $"action-button {Variant.ToString().ToLowerInvariant()} size-{Size.ToString().ToLowerInvariant()}{(Inline ? " inline" : "")}{(Class is null ? "" : " " + Class)}";
}
