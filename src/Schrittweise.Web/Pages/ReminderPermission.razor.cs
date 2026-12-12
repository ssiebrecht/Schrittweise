using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;
using Schrittweise.Application.Settings;
using Schrittweise.Infrastructure.Browser;

namespace Schrittweise.Web.Pages;

/// <summary>Asked once, after the first routine with a reminder was saved.</summary>
public partial class ReminderPermission
{
    private (string Title, string Body)? _example;
    private bool _busy;

    /// <summary>The routine that was just saved, used for the example.</summary>
    [SupplyParameterFromQuery(Name = "routine")]
    public Guid? RoutineId { get; set; }

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    [Inject]
    private IBrowserNotifications Notifications { get; set; } = default!;

    [Inject]
    private ReminderScheduler Reminders { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        if (RoutineId is not { } id)
        {
            _example = ("Mittagsroutine", "Erster Schritt: Essen warm machen. 4 Schritte, etwa 37 Minuten.");
            return;
        }

        var detail = await Mediator.Send(new GetRoutineDetailQuery(id));
        if (!detail.IsError && detail.Value.Steps.Count > 0)
        {
            var routine = detail.Value;
            _example = (routine.Name,
                $"Erster Schritt: {routine.Steps[0].Title}. {German.Steps(routine.Steps.Count)}, etwa {routine.TotalMinutes} Minuten.");
        }
    }

    private async Task AllowAsync()
    {
        _busy = true;
        await Notifications.RequestPermissionAsync();

        // The in-app reminder works even if the browser blocks notifications.
        State.Apply(await Mediator.Send(new SetRemindersEnabledCommand(true)));
        await Reminders.CheckNowAsync();
        Navigation.NavigateTo("", replace: true);
    }

    private async Task DeclineAsync()
    {
        _busy = true;
        State.Apply(await Mediator.Send(new SetRemindersEnabledCommand(false)));
        Navigation.NavigateTo("", replace: true);
    }
}
