using ErrorOr;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Settings;

namespace Schrittweise.Domain.Focus;

/// <summary>
/// A running focus timer for one routine or TODO. Only the timer lives here:
/// which steps are done is stored in the routine or TODO itself.
/// </summary>
public sealed class FocusSession : AggregateRoot<FocusTarget>
{
    public static readonly TimeSpan ExtendStep = TimeSpan.FromMinutes(5);

    private FocusSession(
        FocusTarget target,
        FocusMode mode,
        DateOnly date,
        StepId? currentStepId,
        FocusTimer timer,
        PomodoroPhase phase,
        int completedFocusPhases,
        bool isFinished)
        : base(target)
    {
        Mode = mode;
        Date = date;
        CurrentStepId = currentStepId;
        Timer = timer;
        Phase = phase;
        CompletedFocusPhases = completedFocusPhases;
        IsFinished = isFinished;
    }

    public FocusTarget Target => Id;

    public FocusMode Mode { get; }

    /// <summary>The day the session belongs to (routines track progress per day).</summary>
    public DateOnly Date { get; }

    /// <summary>Step-by-step only: the step the timer runs for.</summary>
    public StepId? CurrentStepId { get; private set; }

    public FocusTimer Timer { get; private set; }

    /// <summary>Pomodoro only.</summary>
    public PomodoroPhase Phase { get; private set; }

    /// <summary>Pomodoro only: focus phases finished in the current round.</summary>
    public int CompletedFocusPhases { get; private set; }

    public bool IsFinished { get; private set; }

    public bool IsPaused => !IsFinished && !Timer.IsRunning;

    public bool IsBreak => Mode == FocusMode.Pomodoro && Phase != PomodoroPhase.Focus;

    public static FocusSession StartStepByStep(FocusTarget target, DateOnly date, StepId step, TimeSpan duration, DateTimeOffset now) =>
        new(target, FocusMode.StepByStep, date, step, FocusTimer.StartNew(duration, now), PomodoroPhase.Focus, 0, false);

    public static FocusSession StartPomodoro(FocusTarget target, DateOnly date, PomodoroSettings settings, DateTimeOffset now) =>
        new(target, FocusMode.Pomodoro, date, null, FocusTimer.StartNew(settings.Focus, now), PomodoroPhase.Focus, 0, false);

    internal static FocusSession Rehydrate(
        FocusTarget target,
        FocusMode mode,
        DateOnly date,
        StepId? currentStepId,
        FocusTimer timer,
        PomodoroPhase phase,
        int completedFocusPhases,
        bool isFinished) =>
        new(target, mode, date, currentStepId, timer, phase, completedFocusPhases, isFinished);

    public void Pause(DateTimeOffset now)
    {
        if (!IsFinished)
        {
            Timer = Timer.Pause(now);
        }
    }

    public void Resume(DateTimeOffset now)
    {
        if (!IsFinished)
        {
            Timer = Timer.Resume(now);
        }
    }

    public ErrorOr<Success> ExtendCurrentStep()
    {
        if (Mode != FocusMode.StepByStep)
        {
            return FocusErrors.WrongMode;
        }

        if (IsFinished)
        {
            return FocusErrors.Finished;
        }

        Timer = Timer.Extend(ExtendStep);
        return Result.Success;
    }

    /// <summary>Step-by-step: start the timer for another step.</summary>
    public ErrorOr<Success> MoveToStep(StepId step, TimeSpan duration, DateTimeOffset now)
    {
        if (Mode != FocusMode.StepByStep)
        {
            return FocusErrors.WrongMode;
        }

        CurrentStepId = step;
        Timer = FocusTimer.StartNew(duration, now);
        IsFinished = false;
        return Result.Success;
    }

    public void Finish(DateTimeOffset now)
    {
        Timer = Timer.Pause(now);
        CurrentStepId = null;
        IsFinished = true;
    }

    /// <summary>
    /// Pomodoro: moves through every phase that has ended until <paramref name="now"/>,
    /// also those missed while the tab was closed. Returns true if the phase changed.
    /// </summary>
    public bool AdvancePomodoro(DateTimeOffset now, PomodoroSettings settings)
    {
        if (Mode != FocusMode.Pomodoro || IsFinished || !Timer.IsRunning)
        {
            return false;
        }

        var changed = false;
        // Guard against absurd loops after very long absences.
        for (var i = 0; i < 1000 && Timer.IsExpired(now); i++)
        {
            var phaseEnd = Timer.EndsAt!.Value;
            NextPhase(phaseEnd, settings);
            changed = true;
        }

        return changed;
    }

    public ErrorOr<Success> SkipBreak(DateTimeOffset now, PomodoroSettings settings)
    {
        if (Mode != FocusMode.Pomodoro)
        {
            return FocusErrors.WrongMode;
        }

        if (!IsBreak)
        {
            return FocusErrors.NotInBreak;
        }

        NextPhase(now, settings);
        return Result.Success;
    }

    /// <summary>The focus phase that is running, or comes next during a break (1-based).</summary>
    public int CurrentFocusPhaseNumber(PomodoroSettings settings) => Phase switch
    {
        PomodoroPhase.Focus => Math.Min(CompletedFocusPhases + 1, settings.LongBreakAfter),
        PomodoroPhase.LongBreak => 1,
        _ => CompletedFocusPhases + 1,
    };

    private void NextPhase(DateTimeOffset startOfNextPhase, PomodoroSettings settings)
    {
        switch (Phase)
        {
            case PomodoroPhase.Focus:
                CompletedFocusPhases++;
                if (CompletedFocusPhases >= settings.LongBreakAfter)
                {
                    Phase = PomodoroPhase.LongBreak;
                    Timer = FocusTimer.StartNew(settings.LongBreak, startOfNextPhase);
                }
                else
                {
                    Phase = PomodoroPhase.ShortBreak;
                    Timer = FocusTimer.StartNew(settings.ShortBreak, startOfNextPhase);
                }

                break;

            case PomodoroPhase.LongBreak:
                CompletedFocusPhases = 0;
                Phase = PomodoroPhase.Focus;
                Timer = FocusTimer.StartNew(settings.Focus, startOfNextPhase);
                break;

            case PomodoroPhase.ShortBreak:
            default:
                Phase = PomodoroPhase.Focus;
                Timer = FocusTimer.StartNew(settings.Focus, startOfNextPhase);
                break;
        }
    }
}
