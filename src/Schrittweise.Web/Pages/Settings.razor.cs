using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Settings;
using Schrittweise.Infrastructure.Browser;

namespace Schrittweise.Web.Pages;

/// <summary>Reminders, Pomodoro times, font size and the legal pages.</summary>
public partial class Settings : IDisposable
{
    private NotificationPermission _permission = NotificationPermission.Default;

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    [Inject]
    private IBrowserNotifications Notifications { get; set; } = default!;

    [Inject]
    private ReminderScheduler Reminders { get; set; } = default!;

    private string ReminderFootnote => _permission switch
    {
        NotificationPermission.Unsupported =>
            "Dieser Browser zeigt keine Benachrichtigungen. Erinnerungen erscheinen als Hinweis in Schrittweise, solange die App in einem Tab geöffnet ist.",
        _ => "Erinnerungen kommen, solange Schrittweise in einem Browser-Tab geöffnet ist.",
    };

    protected override async Task OnInitializedAsync()
    {
        State.Changed += OnStateChanged;
        _permission = await Notifications.GetPermissionAsync();
    }

    public void Dispose() => State.Changed -= OnStateChanged;

    private void OnStateChanged() => InvokeAsync(StateHasChanged);

    private async Task SetRemindersAsync(bool enabled)
    {
        if (enabled && _permission == NotificationPermission.Default)
        {
            _permission = await Notifications.RequestPermissionAsync();
        }

        State.Apply(await Mediator.Send(new SetRemindersEnabledCommand(enabled)));
        if (enabled)
        {
            await Reminders.CheckNowAsync();
        }
    }

    private async Task CheckPermissionAsync() => _permission = await Notifications.GetPermissionAsync();
}
