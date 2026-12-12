using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Todos;
using TodoDetailView = Schrittweise.Application.Todos.TodoDetail;

namespace Schrittweise.Web.Pages;

/// <summary>One TODO: tick off its steps, start the focus timer, mark it as done.</summary>
public partial class TodoDetail : IDisposable
{
    private TodoDetailView? _detail;
    private bool _notFound;

    [Parameter]
    public Guid Id { get; set; }

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    [Inject]
    private SnackbarService Snackbar { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private IReadOnlyList<StepState> StepStates => _detail?.Steps.Select(s => s.State).ToList() ?? [];

    protected override async Task OnParametersSetAsync()
    {
        State.DataChanged -= OnDataChanged;
        State.DataChanged += OnDataChanged;
        await LoadAsync();
    }

    public void Dispose() => State.DataChanged -= OnDataChanged;

    private async Task LoadAsync()
    {
        var result = await Mediator.Send(new GetTodoDetailQuery(Id));
        _notFound = result.IsError;
        _detail = result.IsError ? null : result.Value;
    }

    private async Task ToggleAsync(Guid stepId)
    {
        await Mediator.Send(new ToggleTodoStepCommand(Id, stepId));
        await LoadAsync();
    }

    private async Task CompleteAsync()
    {
        var name = _detail?.Name ?? "TODO";
        var result = await Mediator.Send(new CompleteTodoCommand(Id));
        if (result.IsError)
        {
            await LoadAsync();
            return;
        }

        var id = Id;
        Snackbar.Show($"{name} erledigt", "Rückgängig", async () =>
        {
            await Mediator.Send(new ReopenTodoCommand(id));
            State.NotifyDataChanged();
        });
        Navigation.NavigateTo("todos");
    }

    private async Task ReopenAsync()
    {
        await Mediator.Send(new ReopenTodoCommand(Id));
        await LoadAsync();
    }

    private void OnDataChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });
}
