using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Todos;

namespace Schrittweise.Web.Pages;

/// <summary>Open TODOs with their progress, then the finished ones.</summary>
public partial class Todos : IDisposable
{
    private TodoList? _list;

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    private bool IsEmpty => _list is { Open.Count: 0, Done.Count: 0 };

    protected override async Task OnInitializedAsync()
    {
        State.DataChanged += OnDataChanged;
        await LoadAsync();
    }

    public void Dispose() => State.DataChanged -= OnDataChanged;

    private async Task LoadAsync() => _list = await Mediator.Send(new GetTodosQuery());

    private void OnDataChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });
}
