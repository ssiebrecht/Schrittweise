using ErrorOr;
using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;

namespace Schrittweise.Application.Routines;

// ---------- Create ----------

/// <param name="ShowReminderPrompt">True when this is the moment to ask "Sollen wir dich erinnern?".</param>
public sealed record RoutineCreated(Guid Id, bool ShowReminderPrompt);

public sealed record CreateRoutineCommand(
    string Name,
    TimeOnly? Time,
    IReadOnlyList<DayOfWeek> Days,
    bool RemindAtTime,
    FocusMode FocusMode,
    IReadOnlyList<StepInput> Steps) : IRequest<ErrorOr<RoutineCreated>>;

internal sealed class CreateRoutineHandler(IRoutineRepository routines, ISettingsRepository settings)
    : IRequestHandler<CreateRoutineCommand, ErrorOr<RoutineCreated>>
{
    public async Task<ErrorOr<RoutineCreated>> Handle(CreateRoutineCommand request, CancellationToken cancellationToken)
    {
        var routine = Routine.Create(
            request.Name,
            request.Time,
            request.Days,
            request.RemindAtTime,
            request.FocusMode,
            request.Steps.ToDrafts());

        if (routine.IsError)
        {
            return routine.Errors;
        }

        await routines.AddAsync(routine.Value, cancellationToken);

        var userSettings = await settings.GetAsync(cancellationToken);
        var showPrompt = request.RemindAtTime && !userSettings.NotificationPromptShown;
        return new RoutineCreated(routine.Value.Id.Value, showPrompt);
    }
}

// ---------- Update ----------

public sealed record UpdateRoutineCommand(
    Guid Id,
    string Name,
    TimeOnly? Time,
    IReadOnlyList<DayOfWeek> Days,
    bool RemindAtTime,
    FocusMode FocusMode,
    IReadOnlyList<StepInput> Steps) : IRequest<ErrorOr<Updated>>;

internal sealed class UpdateRoutineHandler(IRoutineRepository routines, IFocusSessionRepository sessions)
    : IRequestHandler<UpdateRoutineCommand, ErrorOr<Updated>>
{
    public async Task<ErrorOr<Updated>> Handle(UpdateRoutineCommand request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null || routine.IsDeleted)
        {
            return RoutineErrors.NotFound;
        }

        var previousMode = routine.FocusMode;
        var result = routine.Update(
            request.Name,
            request.Time,
            request.Days,
            request.RemindAtTime,
            request.FocusMode,
            request.Steps.ToDrafts());

        if (result.IsError)
        {
            return result.Errors;
        }

        await routines.UpdateAsync(routine, cancellationToken);

        // A running timer for another mode or a removed step makes no sense anymore.
        var target = FocusTarget.For(routine.Id);
        var session = await sessions.GetAsync(target, cancellationToken);
        if (session is not null &&
            (previousMode != routine.FocusMode ||
             session.CurrentStepId is { } stepId && routine.FindStep(stepId) is null))
        {
            await sessions.RemoveAsync(target, cancellationToken);
        }

        return result.Value;
    }
}

// ---------- Delete / Restore ----------

public sealed record DeleteRoutineCommand(Guid Id) : IRequest<ErrorOr<DeletedItem>>;

internal sealed class DeleteRoutineHandler(IRoutineRepository routines, IFocusSessionRepository sessions, TimeProvider time)
    : IRequestHandler<DeleteRoutineCommand, ErrorOr<DeletedItem>>
{
    public async Task<ErrorOr<DeletedItem>> Handle(DeleteRoutineCommand request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null)
        {
            return RoutineErrors.NotFound;
        }

        var result = routine.Delete(time.Now());
        if (result.IsError)
        {
            return result.Errors;
        }

        await routines.UpdateAsync(routine, cancellationToken);
        await sessions.RemoveAsync(FocusTarget.For(routine.Id), cancellationToken);
        return new DeletedItem(routine.Id.Value, routine.Name);
    }
}

public sealed record RestoreRoutineCommand(Guid Id) : IRequest<ErrorOr<Success>>;

internal sealed class RestoreRoutineHandler(IRoutineRepository routines)
    : IRequestHandler<RestoreRoutineCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(RestoreRoutineCommand request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null)
        {
            return RoutineErrors.NotFound;
        }

        routine.Restore();
        await routines.UpdateAsync(routine, cancellationToken);
        return Result.Success;
    }
}

// ---------- Skip today ----------

public sealed record SkipRoutineTodayCommand(Guid Id) : IRequest<ErrorOr<Success>>;

internal sealed class SkipRoutineTodayHandler(IRoutineRepository routines, IFocusSessionRepository sessions, TimeProvider time)
    : IRequestHandler<SkipRoutineTodayCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(SkipRoutineTodayCommand request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null || routine.IsDeleted)
        {
            return RoutineErrors.NotFound;
        }

        var result = routine.SkipDay(time.Today());
        if (result.IsError)
        {
            return result.Errors;
        }

        await routines.UpdateAsync(routine, cancellationToken);
        await sessions.RemoveAsync(FocusTarget.For(routine.Id), cancellationToken);
        return result.Value;
    }
}

public sealed record UndoSkipRoutineTodayCommand(Guid Id) : IRequest<ErrorOr<Success>>;

internal sealed class UndoSkipRoutineTodayHandler(IRoutineRepository routines, TimeProvider time)
    : IRequestHandler<UndoSkipRoutineTodayCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(UndoSkipRoutineTodayCommand request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null || routine.IsDeleted)
        {
            return RoutineErrors.NotFound;
        }

        var result = routine.UndoSkipDay(time.Today());
        await routines.UpdateAsync(routine, cancellationToken);
        return result;
    }
}

// ---------- Toggle step (today) ----------

public sealed record ToggleRoutineStepCommand(Guid Id, Guid StepId) : IRequest<ErrorOr<StepState>>;

internal sealed class ToggleRoutineStepHandler(IRoutineRepository routines, TimeProvider time)
    : IRequestHandler<ToggleRoutineStepCommand, ErrorOr<StepState>>
{
    public async Task<ErrorOr<StepState>> Handle(ToggleRoutineStepCommand request, CancellationToken cancellationToken)
    {
        var routine = await routines.GetByIdAsync(new RoutineId(request.Id), cancellationToken);
        if (routine is null || routine.IsDeleted)
        {
            return RoutineErrors.NotFound;
        }

        var result = routine.ToggleStep(time.Today(), new StepId(request.StepId));
        if (!result.IsError)
        {
            await routines.UpdateAsync(routine, cancellationToken);
        }

        return result;
    }
}
