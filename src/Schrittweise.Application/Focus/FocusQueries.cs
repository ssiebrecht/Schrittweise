using ErrorOr;
using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;

namespace Schrittweise.Application.Focus;

public sealed record FocusStepRow(Guid Id, string Title, int? Minutes, StepState State, bool IsCurrent);

public sealed record FocusState(
    FocusTarget Target,
    string Name,
    FocusMode Mode,
    bool IsFinished,
    bool IsPaused,
    TimeSpan Duration,
    TimeSpan Remaining,
    TimeSpan Overtime,
    /// <summary>Remaining share of the timer, 0..1, for the ring.</summary>
    double RemainingFraction,
    int CurrentStepNumber,
    string? CurrentStepTitle,
    bool CanSkip,
    PomodoroPhase Phase,
    int PhaseNumber,
    int PhasesPerRound,
    int CompletedPhases,
    IReadOnlyList<FocusStepRow> Steps,
    int DoneCount,
    int SkippedCount,
    bool AllStepsDone,
    string? NextUp)
{
    public bool IsOvertime => Mode == FocusMode.StepByStep && !IsFinished && Overtime > TimeSpan.Zero;

    public bool IsBreak => Mode == FocusMode.Pomodoro && Phase != PomodoroPhase.Focus;
}

public sealed record GetFocusStateQuery(FocusTarget Target) : IRequest<ErrorOr<FocusState>>;

internal sealed class GetFocusStateHandler(
    IFocusSessionRepository sessions,
    FocusSubjects subjects,
    IRoutineRepository routines,
    ISettingsRepository settings,
    TimeProvider time)
    : IRequestHandler<GetFocusStateQuery, ErrorOr<FocusState>>
{
    public async Task<ErrorOr<FocusState>> Handle(GetFocusStateQuery request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(request.Target, cancellationToken);
        if (session is null)
        {
            return FocusErrors.NotFound;
        }

        var loaded = await subjects.LoadAsync(request.Target, session.Date, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var subject = loaded.Value;
        var now = time.Now();
        var pomodoro = (await settings.GetAsync(cancellationToken)).Pomodoro;
        var steps = subject.Steps;
        var timer = session.Timer;

        var currentIndex = session.CurrentStepId is { } currentId
            ? steps.ToList().FindIndex(s => s.Id == currentId)
            : -1;

        var rows = steps
            .Select((s, i) => new FocusStepRow(s.Id.Value, s.Title, s.Minutes, s.State, i == currentIndex && !session.IsFinished))
            .ToList();

        var remaining = timer.Remaining(now);
        var fraction = timer.Duration > TimeSpan.Zero ? remaining / timer.Duration : 0;

        var completedPhases = session.Phase == PomodoroPhase.Focus
            ? session.CompletedFocusPhases + 1
            : session.CompletedFocusPhases;

        var nextUp = request.Target.Kind == FocusTargetKind.Routine && session.IsFinished
            ? await NextRoutineTodayAsync(request.Target.Id, cancellationToken)
            : null;

        return new FocusState(
            request.Target,
            subject.Name,
            session.Mode,
            session.IsFinished,
            session.IsPaused,
            timer.Duration,
            remaining,
            timer.Overtime(now),
            Math.Clamp(fraction, 0, 1),
            currentIndex + 1,
            currentIndex >= 0 ? steps[currentIndex].Title : null,
            CanSkip: !subject.SkipKeepsStepOpen || subject.OpenCount > 1,
            session.Phase,
            session.CurrentFocusPhaseNumber(pomodoro),
            pomodoro.LongBreakAfter,
            Math.Min(completedPhases, pomodoro.LongBreakAfter),
            rows,
            steps.Count(s => s.State == StepState.Done),
            steps.Count(s => s.State == StepState.Skipped),
            subject.AllDone,
            nextUp);
    }

    /// <summary>"Abendroutine um 21:30": the next routine today that is still to do.</summary>
    private async Task<string?> NextRoutineTodayAsync(Guid exclude, CancellationToken cancellationToken)
    {
        var today = time.Today();
        var now = time.TimeOfDay();
        var next = (await routines.GetAllAsync(cancellationToken))
            .Where(r => !r.IsDeleted && r.Id.Value != exclude && r.IsScheduledOn(today))
            .Where(r => !r.IsSkippedOn(today) && !r.GetProgress(today).IsComplete && r.Schedule.Time > now)
            .OrderBy(r => r.Schedule.Time)
            .FirstOrDefault();

        return next is null ? null : $"{next.Name} um {German.Time(next.Schedule.Time)}";
    }
}

/// <summary>Whether a focus session for the target is running or paused, for "Fokus fortsetzen".</summary>
public sealed record ActiveFocus(FocusTarget Target, string Name, bool IsPaused);

public sealed record GetActiveFocusQuery : IRequest<IReadOnlyList<ActiveFocus>>;

internal sealed class GetActiveFocusHandler(IFocusSessionRepository sessions, FocusSubjects subjects, TimeProvider time)
    : IRequestHandler<GetActiveFocusQuery, IReadOnlyList<ActiveFocus>>
{
    public async Task<IReadOnlyList<ActiveFocus>> Handle(GetActiveFocusQuery request, CancellationToken cancellationToken)
    {
        var result = new List<ActiveFocus>();
        var today = time.Today();
        foreach (var session in await sessions.GetAllAsync(cancellationToken))
        {
            if (session.IsFinished || session.Target.Kind == FocusTargetKind.Routine && session.Date != today)
            {
                continue;
            }

            var subject = await subjects.LoadAsync(session.Target, session.Date, cancellationToken);
            if (!subject.IsError)
            {
                result.Add(new ActiveFocus(session.Target, subject.Value.Name, session.IsPaused));
            }
        }

        return result;
    }
}
