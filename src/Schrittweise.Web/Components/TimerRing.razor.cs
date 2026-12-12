using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

public enum RingTone
{
    /// <summary>Running: teal.</summary>
    Focus,

    /// <summary>Paused: grey.</summary>
    Paused,

    /// <summary>Pomodoro break: brown.</summary>
    Break,

    /// <summary>Time is up: a closed teal circle.</summary>
    Full,
}

/// <summary>The countdown ring: the arc shows the time that is left.</summary>
public partial class TimerRing
{
    /// <summary>200 for step by step, 220 for Pomodoro.</summary>
    [Parameter]
    public int Size { get; set; } = 200;

    /// <summary>Remaining share, 0 to 1.</summary>
    [Parameter]
    public double Fraction { get; set; }

    [Parameter]
    public RingTone Tone { get; set; }

    [Parameter, EditorRequired]
    public string AriaLabel { get; set; } = "";

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private int Center => Size / 2;

    private int Radius => Size / 2 - 10;

    private string DashArray
    {
        get
        {
            var circumference = 2 * Math.PI * Radius;
            var arc = circumference * Math.Clamp(Fraction, 0, 1);
            return string.Create(CultureInfo.InvariantCulture, $"{arc:0.0} {circumference:0.0}");
        }
    }
}
