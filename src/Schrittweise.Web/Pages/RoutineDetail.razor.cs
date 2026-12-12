using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;
using RoutineDetailView = Schrittweise.Application.Routines.RoutineDetail;

namespace Schrittweise.Web.Pages;

/// <summary>One routine: when it is due, its steps for today, start the focus timer or skip today.</summary>
public partial class RoutineDetail : IDisposable
{
    private RoutineDetailView? _detail;
    private bool _notFound;

    [Parameter]
    public Guid Id { get; set; }

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    private IReadOnlyList<StepState> StepStates => _detail?.Steps.Select(s => s.State).ToList() ?? [];

    private bool CanToggleSteps => _detail is { IsScheduledToday: true, IsSkippedToday: false };

    protected override async Task OnParametersSetAsync()
    {
        State.DataChanged -= OnDataChanged;
        State.DataChanged += OnDataChanged;
        await LoadAsync();
    }

    public void Dispose() => State.DataChanged -= OnDataChanged;

    private async Task LoadAsync()
    {
        var result = await Mediator.Send(new GetRoutineDetailQuery(Id));
        _notFound = result.IsError;
        _detail = result.IsError ? null : result.Value;
    }

    private async Task ToggleAsync(Guid stepId)
    {
        await Mediator.Send(new ToggleRoutineStepCommand(Id, stepId));
        await LoadAsync();
    }

    private async Task SkipAsync()
    {
        await Mediator.Send(new SkipRoutineTodayCommand(Id));
        await LoadAsync();
    }

    private async Task UndoSkipAsync()
    {
        await Mediator.Send(new UndoSkipRoutineTodayCommand(Id));
        await LoadAsync();
    }

    private void OnDataChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });
}
