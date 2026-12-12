using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Todos;

namespace Schrittweise.Web.Pages;

/// <summary>Write down a new TODO or change an existing one.</summary>
public partial class TodoEditor
{
    private Guid? _loadedFor;
    private bool _loaded;
    private bool _notFound;
    private bool _busy;
    private string _name = "";
    private FocusMode _mode = FocusMode.Pomodoro;
    private List<StepEditorItem> _steps = [];
    private FieldErrors _errors = FieldErrors.None;
    private ElementReference _nameInput;

    [Parameter]
    public Guid? Id { get; set; }

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    [Inject]
    private SnackbarService Snackbar { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private bool IsEdit => Id is not null;

    private string Heading => IsEdit ? "TODO bearbeiten" : "Neues TODO";

    private string CancelHref => IsEdit ? $"todos/{Id}" : "todos";

    private EventCallback DeleteCallback => IsEdit ? EventCallback.Factory.Create(this, DeleteAsync) : default;

    protected override async Task OnParametersSetAsync()
    {
        var key = Id ?? Guid.Empty;
        if (_loadedFor == key)
        {
            return;
        }

        _loadedFor = key;
        if (Id is { } id)
        {
            var form = await Mediator.Send(new GetTodoFormQuery(id));
            if (form.IsError)
            {
                _notFound = true;
                return;
            }

            Fill(form.Value);
        }
        else
        {
            Fill(TodoDefaults.NewForm());
        }

        _loaded = true;
    }

    private void Fill(TodoForm form)
    {
        _name = form.Name;
        _mode = form.FocusMode;
        _steps = form.Steps.Select(StepEditorItem.From).ToList();
        if (_steps.Count == 0)
        {
            _steps.Add(new StepEditorItem());
        }
    }

    private IReadOnlyList<StepInput> StepInputs()
    {
        var withMinutes = _mode == FocusMode.StepByStep;
        return _steps
            .Where(s => !string.IsNullOrWhiteSpace(s.Title) || (withMinutes && !string.IsNullOrWhiteSpace(s.MinutesText)))
            .Select(s => s.ToInput(withMinutes))
            .ToList();
    }

    private async Task SaveAsync()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            var steps = StepInputs();
            if (Id is { } id)
            {
                var result = await Mediator.Send(new UpdateTodoCommand(id, _name, _mode, steps));
                if (await ShowErrorsAsync(result.ErrorsOrEmptyList))
                {
                    return;
                }

                Navigation.NavigateTo($"todos/{id}");
            }
            else
            {
                var result = await Mediator.Send(new CreateTodoCommand(_name, _mode, steps));
                if (await ShowErrorsAsync(result.ErrorsOrEmptyList))
                {
                    return;
                }

                Navigation.NavigateTo("todos");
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

        return true;
    }

    private async Task DeleteAsync()
    {
        if (Id is not { } id)
        {
            return;
        }

        var deleted = await Mediator.Send(new DeleteTodoCommand(id));
        if (deleted.IsError)
        {
            _errors = FieldErrors.From(deleted.Errors);
            return;
        }

        var item = deleted.Value;
        Snackbar.Show($"{item.Name} gelöscht", "Rückgängig", async () =>
        {
            await Mediator.Send(new RestoreTodoCommand(item.Id));
            State.NotifyDataChanged();
        });
        Navigation.NavigateTo("todos");
    }
}
