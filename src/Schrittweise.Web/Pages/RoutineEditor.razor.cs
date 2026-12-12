using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;
using Schrittweise.Infrastructure.Browser;

namespace Schrittweise.Web.Pages;

/// <summary>Create a routine (empty or from a template) or change an existing one.</summary>
public partial class RoutineEditor
{
    private Guid? _loadedFor;
    private bool _loaded;
    private bool _notFound;
    private bool _busy;
    private string _name = "";
    private TimeOnly? _time;
    private bool _remind = true;
    private IReadOnlyCollection<DayOfWeek> _days = [];
    private FocusMode _mode = FocusMode.StepByStep;
    private List<StepEditorItem> _steps = [];
    private FieldErrors _errors = FieldErrors.None;
    private NotificationPermission _permission = NotificationPermission.Default;
    private ElementReference _nameInput;
    private ElementReference _timeInput;

    [Parameter]
    public Guid? Id { get; set; }

    /// <summary>Key of the template chosen on "Neue Routine".</summary>
    [SupplyParameterFromQuery(Name = "vorlage")]
    public string? Template { get; set; }

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    [Inject]
    private IBrowserNotifications Notifications { get; set; } = default!;

    [Inject]
    private SnackbarService Snackbar { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private bool IsEdit => Id is not null;

    private string Heading => IsEdit ? "Routine bearbeiten" : "Neue Routine";

    private string CancelHref => IsEdit ? $"routinen/{Id}" : "routinen/neu";

    private EventCallback DeleteCallback => IsEdit ? EventCallback.Factory.Create(this, DeleteAsync) : default;

    /// <summary>Why this routine will not remind, if it will not.</summary>
    private string? ReminderHint =>
        _permission == NotificationPermission.Denied
            ? "Erinnerungen sind in deinem Browser blockiert. Diese Routine erinnert dich erst, wenn du sie für Schrittweise erlaubst."
            : _permission == NotificationPermission.Unsupported
                ? "Dieser Browser kann keine Benachrichtigungen zeigen. Solange Schrittweise geöffnet ist, erinnert dich ein Hinweis in der App."
                : State.Settings is { RemindersEnabled: false, NotificationPromptShown: true }
                    ? "Erinnerungen sind in den Einstellungen ausgeschaltet. Diese Routine erinnert dich erst, wenn du sie dort einschaltest."
                    : null;

    protected override async Task OnParametersSetAsync()
    {
        var key = Id ?? Guid.Empty;
        if (_loadedFor == key)
        {
            return;
        }

        _loadedFor = key;
        _permission = await Notifications.GetPermissionAsync();

        if (Id is { } id)
        {
            var form = await Mediator.Send(new GetRoutineFormQuery(id));
            if (form.IsError)
            {
                _notFound = true;
                return;
            }

            Fill(form.Value);
        }
        else
        {
            Fill(await Mediator.Send(new GetNewRoutineFormQuery(Template)));
        }

        _loaded = true;
    }

    private void Fill(RoutineForm form)
    {
        _name = form.Name;
        _time = form.Time;
        _days = form.Days;
        _remind = form.RemindAtTime;
        _mode = form.FocusMode;
        _steps = form.Steps.Select(StepEditorItem.From).ToList();
        if (_steps.Count == 0)
        {
            _steps.Add(new StepEditorItem());
        }
    }

    private IReadOnlyList<StepInput> StepInputs() =>
        _steps
            .Where(s => !string.IsNullOrWhiteSpace(s.Title) || !string.IsNullOrWhiteSpace(s.MinutesText))
            .Select(s => s.ToInput(withMinutes: true))
            .ToList();

    private async Task SaveAsync()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            var time = _time is { } t ? new TimeOnly(t.Hour, t.Minute) : (TimeOnly?)null;
            var days = _days.ToList();
            var steps = StepInputs();

            if (Id is { } id)
            {
                var result = await Mediator.Send(new UpdateRoutineCommand(id, _name, time, days, _remind, _mode, steps));
                if (await ShowErrorsAsync(result.ErrorsOrEmptyList))
                {
                    return;
                }

                Navigation.NavigateTo($"routinen/{id}");
            }
            else
            {
                var result = await Mediator.Send(new CreateRoutineCommand(_name, time, days, _remind, _mode, steps));
                if (await ShowErrorsAsync(result.ErrorsOrEmptyList))
                {
                    return;
                }

                Navigation.NavigateTo(result.Value.ShowReminderPrompt
                    ? $"erinnerungen?routine={result.Value.Id}"
                    : "");
            }
        }
        finally
        {
            _busy = false;
        }
    }

    /// <returns>True when there were errors.</returns>
    private async Task<bool> ShowErrorsAsync(List<Error> errors)
    {
        _errors = FieldErrors.From(errors);
        if (!_errors.Any)
        {
            return false;
        }

        StateHasChanged();
        if (_errors.Has("Name"))
        {
            await _nameInput.FocusAsync();
        }
        else if (_errors.Has("Time"))
        {
            await _timeInput.FocusAsync();
        }

        return true;
    }

    private async Task DeleteAsync()
    {
        if (Id is not { } id)
        {
            return;
        }

        var deleted = await Mediator.Send(new DeleteRoutineCommand(id));
        if (deleted.IsError)
        {
            _errors = FieldErrors.From(deleted.Errors);
            return;
        }

        var item = deleted.Value;
        Snackbar.Show($"{item.Name} gelöscht", "Rückgängig", async () =>
        {
            await Mediator.Send(new RestoreRoutineCommand(item.Id));
            State.NotifyDataChanged();
        });
        Navigation.NavigateTo("");
    }
}
