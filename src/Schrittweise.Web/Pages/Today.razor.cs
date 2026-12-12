using Microsoft.AspNetCore.Components;
using Schrittweise.Application.Routines;

namespace Schrittweise.Web.Pages;

/// <summary>"Heute": the day strip and the day's routines on a timeline.</summary>
public partial class Today : IDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);

    private readonly CancellationTokenSource _disposed = new();
    private DayOverview? _overview;
    private DateOnly? _selectedDate;

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private AppState State { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        State.DataChanged += OnDataChanged;
        await LoadAsync();
        _ = RefreshPeriodicallyAsync();
    }

    public void Dispose()
    {
        State.DataChanged -= OnDataChanged;
        _disposed.Cancel();
        _disposed.Dispose();
    }

    private async Task LoadAsync() => _overview = await Mediator.Send(new GetDayOverviewQuery(_selectedDate));

    private async Task SelectDayAsync(DateOnly date)
    {
        _selectedDate = date;
        await LoadAsync();
    }

    private async Task SkipAsync(TimelineEntry entry)
    {
        await Mediator.Send(new SkipRoutineTodayCommand(entry.RoutineId));
        await LoadAsync();
    }

    private async Task UndoSkipAsync(TimelineEntry entry)
    {
        await Mediator.Send(new UndoSkipRoutineTodayCommand(entry.RoutineId));
        await LoadAsync();
    }

    private void OnDataChanged() => InvokeAsync(async () =>
    {
        await LoadAsync();
        StateHasChanged();
    });

    /// <summary>Keeps "Jetzt" and "offen" right while the page stays open, also across midnight.</summary>
    private async Task RefreshPeriodicallyAsync()
    {
        using var timer = new PeriodicTimer(RefreshInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(_disposed.Token))
            {
                await InvokeAsync(async () =>
                {
                    await LoadAsync();
                    StateHasChanged();
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Page left.
        }
    }
}
