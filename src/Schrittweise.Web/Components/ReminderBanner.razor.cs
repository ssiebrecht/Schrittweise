using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Reminders;

namespace Schrittweise.Web.Components;

/// <summary>
/// In-app reminder at the top of the phone, styled like the lock screen notification of the design.
/// </summary>
public partial class ReminderBanner : IDisposable
{
    [Inject]
    private ReminderScheduler Scheduler { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override void OnInitialized() => Scheduler.Changed += OnChanged;

    public void Dispose() => Scheduler.Changed -= OnChanged;

    private void OnChanged() => InvokeAsync(StateHasChanged);

    private void Start(DueReminder reminder)
    {
        Scheduler.MarkHandled(reminder.RoutineId);
        Navigation.NavigateTo($"fokus/routine/{reminder.RoutineId}");
    }
}
