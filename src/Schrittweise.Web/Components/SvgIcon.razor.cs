using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

public enum IconName
{
    Back,
    Chevron,
    Gear,
    Play,
    Pause,
    Check,
    Plus,
    Close,
    Drag,
    Minus,
    Clock,
    Calendar,
    Todo,
    Repeat,
    Bell,
}

/// <summary>The line icons of the design, drawn on a 24×24 grid.</summary>
public partial class SvgIcon
{
    [Parameter, EditorRequired]
    public IconName Name { get; set; }

    [Parameter]
    public int Size { get; set; } = 24;

    /// <summary>Overrides the icon's default line width.</summary>
    [Parameter]
    public double? StrokeWidth { get; set; }

    private bool IsFilled => Name == IconName.Play;

    private string StrokeWidthText => (StrokeWidth ?? DefaultStrokeWidth(Name)).ToString(CultureInfo.InvariantCulture);

    private static double DefaultStrokeWidth(IconName name) => name switch
    {
        IconName.Back or IconName.Chevron or IconName.Plus or IconName.Close => 2.5,
        IconName.Check => 3.5,
        IconName.Pause => 3.5,
        IconName.Minus => 3,
        _ => 2,
    };
}
