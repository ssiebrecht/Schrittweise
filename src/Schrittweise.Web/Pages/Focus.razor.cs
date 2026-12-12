using Microsoft.AspNetCore.Components;
using Schrittweise.Infrastructure.Browser;

namespace Schrittweise.Web.Pages;

/// <summary>
/// The focus timer for a routine or a TODO. The time is computed from timestamps, so the page
/// only has to look again every second; leaving the page or reloading it loses nothing.
/// </summary>
public partial class Focus : IDisposable
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

    private readonly CancellationTokenSource _disposed = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private FocusTarget? _target;
    private FocusState? _state;
    private FocusState? _done;
    private bool _notFound;
    private bool _ticking;
    private bool _wasOvertime;
    private PomodoroPhase? _lastPhase;
    private string? _announcement;

    /// <summary>"routine" or "todo".</summary>
    [Parameter]
    public string Kind { get; set; } = "";

    [Parameter]
    public Guid Id { get; set; }

    [Inject]
    private IMediator Mediator { get; set; } = default!;

    [Inject]
    private IBrowserNotifications Notifications { get; set; } = default!;

    [Inject]
    private ReminderScheduler Reminders { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private bool IsRoutine => string.Equals(Kind, "routine", StringComparison.OrdinalIgnoreCase);

    private string BackHref => IsRoutine ? $"routinen/{Id}" : $"todos/{Id}";

    private string BackLabel => IsRoutine ? "Zurück zur Routine" : "Zurück zum TODO";

    /// <summary>Replaces the lock screen timer: the countdown is visible in the browser tab.</summary>
    private string TabTitle
    {
        get
        {
            if (_done is not null)
            {
                return "Geschafft · Schrittweise";
            }

            if (_state is not { } state)
            {
                return "Fokus-Timer · Schrittweise";
            }

            if (state.IsPaused)
            {
                return $"Pausiert · {state.Name}";
            }

            if (state.Mode == FocusMode.StepByStep)
            {
                return state.IsOvertime
                    ? $"+{German.Elapsed(state.Overtime)} · {state.CurrentStepTitle}"
                    : $"{German.Countdown(state.Remaining)} · {state.CurrentStepTitle}";
            }

            var phase = state.Phase switch
            {
                PomodoroPhase.ShortBreak => "Pause",
                PomodoroPhase.LongBreak => "Lange Pause",
                _ => "Fokus",
            };
            return $"{German.Countdown(state.Remaining)} · {phase} · {state.Name}";
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        FocusTargetKind? kind = Kind.ToLowerInvariant() switch
        {
            "routine" => FocusTargetKind.Routine,
            "todo" => FocusTargetKind.Todo,
            _ => null,
        };

        if (kind is null)
        {
            _notFound = true;
            return;
        }

        var target = new FocusTarget(kind.Value, Id);
        if (_target == target)
        {
            return;
        }

        _target = target;
        _state = null;
        _done = null;
        _notFound = false;
        _lastPhase = null;
        _wasOvertime = false;

        // Starting is idempotent: an existing timer simply continues.
        var started = await Mediator.Send(new StartFocusCommand(kind.Value, Id));
        if (started.IsError)
        {
            _notFound = true;
            return;
        }

        if (kind == FocusTargetKind.Routine)
        {
            Reminders.MarkHandled(Id);
        }

        await RefreshAsync(announce: false);

        if (!_ticking)
        {
            _ticking = true;
            _ = TickAsync();
        }
    }

    public void Dispose()
    {
        _disposed.Cancel();
        _disposed.Dispose();
        _gate.Dispose();
    }

    private async Task TickAsync()
    {
        using var timer = new PeriodicTimer(TickInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(_disposed.Token))
            {
                if (_state is null || _done is not null)
                {
                    continue;
                }

                await InvokeAsync(async () =>
                {
                    // Skip this second if the person is just pressing a button.
                    if (!await _gate.WaitAsync(0))
                    {
                        return;
                    }

                    try
                    {
                        await RefreshAsync(announce: true);
                    }
                    finally
                    {
                        _gate.Release();
                    }

                    StateHasChanged();
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Page left.
        }
        catch (ObjectDisposedException)
        {
            // Page left while a tick was running.
        }
    }

    private async Task RefreshAsync(bool announce)
    {
        if (_target is not { } target || _done is not null)
        {
            return;
        }

        await Mediator.Send(new TickFocusCommand(target));
        var result = await Mediator.Send(new GetFocusStateQuery(target));
        if (result.IsError)
        {
            // Ended in another tab, or the routine or TODO is gone.
            _notFound = true;
            _state = null;
            return;
        }

        var state = result.Value;
        if (announce)
        {
            await AnnounceChangesAsync(state);
        }

        _wasOvertime = state.IsOvertime;
        _lastPhase = state.Phase;

        if (state.IsFinished)
        {
            _done = state;
            _state = null;
            await Mediator.Send(new EndFocusCommand(target));
            return;
        }

        _state = state;
    }

    /// <summary>
    /// Tells about "Zeit ist um" and phase changes: on screen for screen readers, and as a
    /// browser notification while the tab is in the background.
    /// </summary>
    private async Task AnnounceChangesAsync(FocusState state)
    {
        string? title = null;
        string? body = null;

        if (state.Mode == FocusMode.StepByStep && state.IsOvertime && !_wasOvertime)
        {
            title = "Zeit ist um";
            body = $"{state.CurrentStepTitle} ({state.Name}). Kein Stress: Mach in Ruhe zu Ende.";
        }
        else if (state.Mode == FocusMode.Pomodoro && _lastPhase is { } last && last != state.Phase)
        {
            (title, body) = state.Phase switch
            {
                PomodoroPhase.ShortBreak => ("Zeit für eine Pause", $"{German.Spoken(state.Duration)} Pause. {state.Name} wartet."),
                PomodoroPhase.LongBreak => ("Zeit für eine lange Pause", $"{German.Spoken(state.Duration)} Pause. Alle Fokusphasen geschafft."),
                _ => ("Weiter geht's", $"Fokusphase {state.PhaseNumber} von {state.PhasesPerRound}: {state.Name}"),
            };
        }

        if (title is null || body is null)
        {
            return;
        }

        _announcement = $"{title}. {body}";
        if (await Notifications.IsPageHiddenAsync())
        {
            await Notifications.ShowAsync(title, body, $"fokus-{Id}");
        }
    }

    private async Task RunAsync(Func<FocusTarget, Task> action)
    {
        if (_target is not { } target)
        {
            return;
        }

        await _gate.WaitAsync();
        try
        {
            await action(target);
            await RefreshAsync(announce: false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private Task PauseAsync() => RunAsync(t => Mediator.Send(new PauseFocusCommand(t)));

    private Task ResumeAsync() => RunAsync(t => Mediator.Send(new ResumeFocusCommand(t)));

    private Task CompleteStepAsync() => RunAsync(t => Mediator.Send(new CompleteCurrentStepCommand(t)));

    private Task SkipStepAsync() => RunAsync(t => Mediator.Send(new SkipCurrentStepCommand(t)));

    private Task ExtendAsync() => RunAsync(t => Mediator.Send(new ExtendCurrentStepCommand(t)));

    private Task SelectStepAsync(Guid stepId) => RunAsync(t => Mediator.Send(new SelectFocusStepCommand(t, stepId)));

    private Task ToggleStepAsync(Guid stepId) => RunAsync(t => Mediator.Send(new ToggleFocusStepCommand(t, stepId)));

    private Task SkipBreakAsync() => RunAsync(t => Mediator.Send(new SkipBreakCommand(t)));

    private Task FinishAsync() => RunAsync(t => Mediator.Send(new FinishFocusCommand(t)));

    /// <summary>"Später weiter": the timer stays paused until the person comes back.</summary>
    private async Task LaterAsync()
    {
        await RunAsync(async t =>
        {
            if (_state is { IsPaused: false })
            {
                await Mediator.Send(new PauseFocusCommand(t));
            }
        });

        Navigation.NavigateTo(BackHref);
    }
}
