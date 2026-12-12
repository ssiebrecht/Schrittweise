using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>
/// The part of a screen that scrolls: a list below fixed content such as a title, a day strip or a timer.
/// Fills the room left on the screen; the scrollbar sits at the screen's right edge.
/// Use it inside a <see cref="ScreenLayout"/> with <see cref="ScreenScroll.List"/>.
/// </summary>
public partial class ScrollArea
{
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Space between the children in px.</summary>
    [Parameter]
    public int Gap { get; set; }

    /// <summary>Keeps a short list at the bottom of the room, like the step list below the focus timer.</summary>
    [Parameter]
    public bool AlignEnd { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string? ContentStyle => Gap > 0 ? $"gap: {Gap}px" : null;
}
