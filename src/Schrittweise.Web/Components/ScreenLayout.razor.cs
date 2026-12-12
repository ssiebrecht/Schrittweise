using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

public enum ScreenKind
{
    /// <summary>"Heute" and "TODOs": large title, pinned area at the bottom.</summary>
    Tab,

    /// <summary>Detail screens with a back arrow.</summary>
    Detail,

    /// <summary>Forms: fixed header, scrolling fields, "Speichern" footer with a line.</summary>
    Form,

    /// <summary>Settings: back arrow stays, content scrolls below it.</summary>
    Settings,

    /// <summary>Welcome and permission screens with a lot of air at the top.</summary>
    Onboarding,
}

/// <summary>What scrolls when the content is taller than the screen.</summary>
public enum ScreenScroll
{
    /// <summary>The whole body below the header: forms and short screens.</summary>
    Screen,

    /// <summary>Only the <see cref="ScrollArea"/> in the body; title, day strip, timer and so on stay where they are.</summary>
    List,
}

/// <summary>The frame of one screen inside the phone: optional fixed header, body, optional footer.</summary>
public partial class ScreenLayout
{
    [Parameter]
    public ScreenKind Kind { get; set; } = ScreenKind.Detail;

    [Parameter]
    public ScreenScroll Scroll { get; set; } = ScreenScroll.Screen;

    /// <summary>Space between the body's children in px (16, 20, 24, 28 or 36).</summary>
    [Parameter]
    public int Gap { get; set; } = 24;

    [Parameter]
    public RenderFragment? Header { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public RenderFragment? Footer { get; set; }

    private string KindName => Kind.ToString().ToLowerInvariant();

    private string BodyClass =>
        $"kind-{KindName} gap-{Gap} scroll-{Scroll.ToString().ToLowerInvariant()} {(Footer is null ? "no-footer" : "with-footer")}";
}
