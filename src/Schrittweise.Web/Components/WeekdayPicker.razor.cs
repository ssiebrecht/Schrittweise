using Microsoft.AspNetCore.Components;

namespace Schrittweise.Web.Components;

/// <summary>Seven round toggle buttons, Monday first.</summary>
public partial class WeekdayPicker
{
    private readonly string _labelId = $"days-label-{Guid.NewGuid():N}";

    [Parameter]
    public IReadOnlyCollection<DayOfWeek> Selected { get; set; } = [];

    [Parameter]
    public EventCallback<IReadOnlyCollection<DayOfWeek>> SelectedChanged { get; set; }

    [Parameter]
    public string? Error { get; set; }

    private string ErrorId => $"{_labelId}-error";

    private Task ToggleAsync(DayOfWeek day)
    {
        var next = Selected.Contains(day)
            ? Selected.Where(d => d != day).ToList()
            : German.Week.Where(d => d == day || Selected.Contains(d)).ToList();

        return SelectedChanged.InvokeAsync(next);
    }
}
