using ErrorOr;
using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;

namespace Schrittweise.Application.Focus;

/// <summary>Shared loading and saving for the focus commands.</summary>
internal abstract class FocusCommandHandler(
    IFocusSessionRepository sessions,
    FocusSubjects subjects,
    ISettingsRepository settings,
    TimeProvider time)
{
    protected TimeProvider Time { get; } = time;

    protected ISettingsRepository Settings { get; } = settings;

    protected async Task<ErrorOr<(FocusSession Session, FocusSubject Subject)>> LoadAsync(
        FocusTarget target,
        CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(target, cancellationToken);
        if (session is null)
        {
            return FocusErrors.NotFound;
        }

        var subject = await subjects.LoadAsync(target, session.Date, cancellationToken);
        if (subject.IsError)
        {
            return subject.Errors;
        }

        return (session, subject.Value);
    }

    protected Task SaveAsync(FocusSession session, CancellationToken cancellationToken) =>
        sessions.SaveAsync(session, cancellationToken);

    /// <summary>Step-by-step: continue with the next open step or finish when none is left.</summary>
    protected ErrorOr<Success> MoveOnFrom(FocusSession session, FocusSubject subject, StepId current)
    {
        var now = Time.Now();
        var next = subject.NextOpenAfter(current);
        if (next is null && subject.Find(current) is { State: StepState.Open } same)
        {
            next = same;
        }

        if (next is null)
        {
            session.Finish(now);
            return subject.OnFinished(now);
        }

        return session.MoveToStep(next.Id, FocusSubject.DurationOf(next), now);
    }
}

// ---------- Start ----------

public sealed record StartFocusCommand(FocusTargetKind Kind, Guid Id) : IRequest<ErrorOr<Success>>;

internal sealed class StartFocusHandler(
    IFocusSessionRepository sessions,
    FocusSubjects subjects,
    ISettingsRepository settings,
    TimeProvider time)
    : IRequestHandler<StartFocusCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(StartFocusCommand request, CancellationToken cancellationToken)
    {
        var target = new FocusTarget(request.Kind, request.Id);
        var today = time.Today();
        var now = time.Now();

        var existing = await sessions.GetAsync(target, cancellationToken);
        if (existing is not null)
        {
            // A finished session is normally ended right away; one left behind (tab closed in between) starts over.
            var stillValid = !existing.IsFinished && (request.Kind == FocusTargetKind.Todo || existing.Date == today);
            if (stillValid)
            {
                return Result.Success;
            }

            await sessions.RemoveAsync(target, cancellationToken);
        }

        var loaded = await subjects.LoadAsync(target, today, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var subject = loaded.Value;
        FocusSession session;
        if (subject.Mode == FocusMode.StepByStep)
        {
            var first = subject.FirstOpen();
            session = FocusSession.StartStepByStep(
                target,
                today,
                (first ?? subject.Steps[0]).Id,
                FocusSubject.DurationOf(first ?? subject.Steps[0]),
                now);

            if (first is null)
            {
                session.Finish(now);
            }
        }
        else
        {
            var userSettings = await settings.GetAsync(cancellationToken);
            session = FocusSession.StartPomodoro(target, today, userSettings.Pomodoro, now);
        }

        await sessions.SaveAsync(session, cancellationToken);
        return Result.Success;
    }
}

// ---------- Pause / resume ----------

public sealed record PauseFocusCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class PauseFocusHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<PauseFocusCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(PauseFocusCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, _) = loaded.Value;
        var userSettings = await Settings.GetAsync(cancellationToken);
        session.AdvancePomodoro(Time.Now(), userSettings.Pomodoro);
        session.Pause(Time.Now());
        await SaveAsync(session, cancellationToken);
        return Result.Success;
    }
}

public sealed record ResumeFocusCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class ResumeFocusHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<ResumeFocusCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(ResumeFocusCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, _) = loaded.Value;
        session.Resume(Time.Now());
        await SaveAsync(session, cancellationToken);
        return Result.Success;
    }
}

// ---------- Step by step ----------

public sealed record CompleteCurrentStepCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class CompleteCurrentStepHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<CompleteCurrentStepCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(CompleteCurrentStepCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, subject) = loaded.Value;
        if (session.Mode != FocusMode.StepByStep || session.CurrentStepId is not { } current)
        {
            return session.IsFinished ? FocusErrors.Finished : FocusErrors.WrongMode;
        }

        var result = subject.MarkDone(current).Then(_ => MoveOnFrom(session, subject, current));
        if (result.IsError)
        {
            return result.Errors;
        }

        await subject.SaveAsync(cancellationToken);
        await SaveAsync(session, cancellationToken);
        return Result.Success;
    }
}

public sealed record SkipCurrentStepCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class SkipCurrentStepHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<SkipCurrentStepCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(SkipCurrentStepCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, subject) = loaded.Value;
        if (session.Mode != FocusMode.StepByStep || session.CurrentStepId is not { } current)
        {
            return session.IsFinished ? FocusErrors.Finished : FocusErrors.WrongMode;
        }

        if (subject.SkipKeepsStepOpen && subject.NextOpenAfter(current) is null)
        {
            // Nothing else to do first: the step stays where it is.
            return Result.Success;
        }

        var result = subject.Skip(current).Then(_ => MoveOnFrom(session, subject, current));
        if (result.IsError)
        {
            return result.Errors;
        }

        await subject.SaveAsync(cancellationToken);
        await SaveAsync(session, cancellationToken);
        return Result.Success;
    }
}

public sealed record ExtendCurrentStepCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class ExtendCurrentStepHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<ExtendCurrentStepCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(ExtendCurrentStepCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, _) = loaded.Value;
        var result = session.ExtendCurrentStep();
        if (!result.IsError)
        {
            await SaveAsync(session, cancellationToken);
        }

        return result;
    }
}

/// <summary>Step-by-step: "Schritt antippen, um ihn vorzuziehen."</summary>
public sealed record SelectFocusStepCommand(FocusTarget Target, Guid StepId) : IRequest<ErrorOr<Success>>;

internal sealed class SelectFocusStepHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<SelectFocusStepCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(SelectFocusStepCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, subject) = loaded.Value;
        var stepId = new StepId(request.StepId);
        var step = subject.Find(stepId);
        if (session.Mode != FocusMode.StepByStep || step is null || step.State == StepState.Done || session.CurrentStepId == stepId)
        {
            return Result.Success;
        }

        if (step.State == StepState.Skipped)
        {
            var reopened = subject.Reopen(stepId);
            if (reopened.IsError)
            {
                return reopened.Errors;
            }

            await subject.SaveAsync(cancellationToken);
        }

        var moved = session.MoveToStep(stepId, FocusSubject.DurationOf(step), Time.Now());
        if (moved.IsError)
        {
            return moved.Errors;
        }

        await SaveAsync(session, cancellationToken);
        return Result.Success;
    }
}

// ---------- Pomodoro ----------

/// <summary>Pomodoro: tick a step on the checklist.</summary>
public sealed record ToggleFocusStepCommand(FocusTarget Target, Guid StepId) : IRequest<ErrorOr<StepState>>;

internal sealed class ToggleFocusStepHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<ToggleFocusStepCommand, ErrorOr<StepState>>
{
    public async Task<ErrorOr<StepState>> Handle(ToggleFocusStepCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (_, subject) = loaded.Value;
        var result = subject.Toggle(new StepId(request.StepId));
        if (!result.IsError)
        {
            await subject.SaveAsync(cancellationToken);
        }

        return result;
    }
}

public sealed record SkipBreakCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class SkipBreakHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<SkipBreakCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(SkipBreakCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, _) = loaded.Value;
        var userSettings = await Settings.GetAsync(cancellationToken);
        session.AdvancePomodoro(Time.Now(), userSettings.Pomodoro);
        var result = session.SkipBreak(Time.Now(), userSettings.Pomodoro);
        if (!result.IsError)
        {
            await SaveAsync(session, cancellationToken);
        }

        return result;
    }
}

/// <summary>Moves a Pomodoro timer through the phases that have ended. Returns true if the phase changed.</summary>
public sealed record TickFocusCommand(FocusTarget Target) : IRequest<ErrorOr<bool>>;

internal sealed class TickFocusHandler(IFocusSessionRepository sessions, ISettingsRepository settings, TimeProvider time)
    : IRequestHandler<TickFocusCommand, ErrorOr<bool>>
{
    public async Task<ErrorOr<bool>> Handle(TickFocusCommand request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(request.Target, cancellationToken);
        if (session is null)
        {
            return FocusErrors.NotFound;
        }

        if (session.Mode != FocusMode.Pomodoro)
        {
            return false;
        }

        var userSettings = await settings.GetAsync(cancellationToken);
        var changed = session.AdvancePomodoro(time.Now(), userSettings.Pomodoro);
        if (changed)
        {
            await sessions.SaveAsync(session, cancellationToken);
        }

        return changed;
    }
}

// ---------- Finish / end ----------

/// <summary>Pomodoro: "TODO abschließen" / "Routine abschließen" once every step is done.</summary>
public sealed record FinishFocusCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class FinishFocusHandler(IFocusSessionRepository sessions, FocusSubjects subjects, ISettingsRepository settings, TimeProvider time)
    : FocusCommandHandler(sessions, subjects, settings, time), IRequestHandler<FinishFocusCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(FinishFocusCommand request, CancellationToken cancellationToken)
    {
        var loaded = await LoadAsync(request.Target, cancellationToken);
        if (loaded.IsError)
        {
            return loaded.Errors;
        }

        var (session, subject) = loaded.Value;
        if (!subject.AllDone)
        {
            return FocusErrors.StepsOpen;
        }

        var now = Time.Now();
        var result = subject.OnFinished(now);
        if (result.IsError)
        {
            return result.Errors;
        }

        session.Finish(now);
        await subject.SaveAsync(cancellationToken);
        await SaveAsync(session, cancellationToken);
        return Result.Success;
    }
}

/// <summary>Leaves the "Geschafft." screen: the session is gone afterwards.</summary>
public sealed record EndFocusCommand(FocusTarget Target) : IRequest<ErrorOr<Success>>;

internal sealed class EndFocusHandler(IFocusSessionRepository sessions) : IRequestHandler<EndFocusCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(EndFocusCommand request, CancellationToken cancellationToken)
    {
        await sessions.RemoveAsync(request.Target, cancellationToken);
        return Result.Success;
    }
}
