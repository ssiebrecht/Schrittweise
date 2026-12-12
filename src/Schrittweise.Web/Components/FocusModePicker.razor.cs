using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Choice between one Pomodoro timer for everything and one timer per step.</summary>
public partial class FocusModePicker
{
    private readonly string _labelId = $"timer-label-{Guid.NewGuid():N}";

    [Parameter]
    public FocusMode Value { get; set; }

    [Parameter]
    public EventCallback<FocusMode> ValueChanged { get; set; }

    /// <summary>"das ganze TODO" or "die ganze Routine".</summary>
    [Parameter, EditorRequired]
    public string WholeThing { get; set; } = "";

    [Parameter]
    public int FocusMinutes { get; set; } = 25;

    [Parameter]
    public int BreakMinutes { get; set; } = 5;

    private string Hint => Value == FocusMode.Pomodoro
        ? $"Ein Timer für {WholeThing}: {FocusMinutes} Minuten Fokus, {BreakMinutes} Minuten Pause."
        : "Jeder Schritt bekommt seine eigene Zeit.";

    private Task SelectAsync(FocusMode mode) => mode == Value ? Task.CompletedTask : ValueChanged.InvokeAsync(mode);
}
