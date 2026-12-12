using ErrorOr;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Application.Focus;

public sealed record FocusStep(StepId Id, string Title, int? Minutes, StepState State);

/// <summary>
/// The routine or TODO a focus session works on, seen through one interface.
/// Step states live in the routine (per day) or in the TODO.
/// </summary>
internal abstract class FocusSubject
{
    /// <summary>Used when a TODO step has no duration of its own.</summary>
    public static readonly TimeSpan FallbackStepDuration = TimeSpan.FromMinutes(10);

    public abstract FocusTarget Target { get; }

    public abstract string Name { get; }

    public abstract FocusMode Mode { get; }

    public abstract IReadOnlyList<FocusStep> Steps { get; }

    /// <summary>Whether skipping keeps a step for later instead of marking it as skipped.</summary>
    public abstract bool SkipKeepsStepOpen { get; }

    public FocusStep? Find(StepId id) => Steps.FirstOrDefault(s => s.Id == id);

    public FocusStep? FirstOpen() => Steps.FirstOrDefault(s => s.State == StepState.Open);

    public FocusStep? NextOpenAfter(StepId current)
    {
        var steps = Steps;
        var index = steps.ToList().FindIndex(s => s.Id == current);
        for (var i = 1; i < steps.Count; i++)
        {
            var step = steps[(index + i + steps.Count) % steps.Count];
            if (step.State == StepState.Open)
            {
                return step;
            }
        }

        return null;
    }

    public int OpenCount => Steps.Count(s => s.State == StepState.Open);

    public bool AllDone => Steps.Count > 0 && Steps.All(s => s.State == StepState.Done);

    public static TimeSpan DurationOf(FocusStep step) =>
        step.Minutes is { } minutes ? TimeSpan.FromMinutes(minutes) : FallbackStepDuration;

    public abstract ErrorOr<Success> MarkDone(StepId id);

    public abstract ErrorOr<Success> Skip(StepId id);

    public abstract ErrorOr<Success> Reopen(StepId id);

    public abstract ErrorOr<StepState> Toggle(StepId id);

    /// <summary>Called when the last step is resolved or the user finishes the session.</summary>
    public abstract ErrorOr<Success> OnFinished(DateTimeOffset now);

    public abstract Task SaveAsync(CancellationToken cancellationToken);
}

internal sealed class RoutineFocusSubject(Routine routine, DateOnly date, IRoutineRepository repository) : FocusSubject
{
    public Routine Routine => routine;

    public override FocusTarget Target => FocusTarget.For(routine.Id);

    public override string Name => routine.Name;

    public override FocusMode Mode => routine.FocusMode;

    public override IReadOnlyList<FocusStep> Steps =>
        routine.Steps.Select(s => new FocusStep(s.Id, s.Title, s.DurationMinutes, routine.GetStepState(date, s.Id))).ToList();

    public override bool SkipKeepsStepOpen => false;

    public override ErrorOr<Success> MarkDone(StepId id) => routine.MarkStepDone(date, id);

    public override ErrorOr<Success> Skip(StepId id) => routine.SkipStep(date, id);

    public override ErrorOr<Success> Reopen(StepId id) => routine.ReopenStep(date, id);

    public override ErrorOr<StepState> Toggle(StepId id) => routine.ToggleStep(date, id);

    public override ErrorOr<Success> OnFinished(DateTimeOffset now) => Result.Success;

    public override Task SaveAsync(CancellationToken cancellationToken) => repository.UpdateAsync(routine, cancellationToken);
}

internal sealed class TodoFocusSubject(Todo todo, ITodoRepository repository) : FocusSubject
{
    public override FocusTarget Target => FocusTarget.For(todo.Id);

    public override string Name => todo.Name;

    public override FocusMode Mode => todo.FocusMode;

    public override IReadOnlyList<FocusStep> Steps =>
        todo.Steps.Select(s => new FocusStep(s.Id, s.Title, s.DurationMinutes, s.State)).ToList();

    /// <summary>A TODO is not repeated, so a skipped step simply comes later.</summary>
    public override bool SkipKeepsStepOpen => true;

    public override ErrorOr<Success> MarkDone(StepId id) => todo.MarkStepDone(id);

    public override ErrorOr<Success> Skip(StepId id) => Result.Success;

    public override ErrorOr<Success> Reopen(StepId id) => todo.ReopenStep(id);

    public override ErrorOr<StepState> Toggle(StepId id) => todo.ToggleStep(id);

    public override ErrorOr<Success> OnFinished(DateTimeOffset now) =>
        todo.IsCompleted ? Result.Success : todo.Complete(now);

    public override Task SaveAsync(CancellationToken cancellationToken) => repository.UpdateAsync(todo, cancellationToken);
}

/// <summary>Loads the routine or TODO behind a focus target.</summary>
internal sealed class FocusSubjects(IRoutineRepository routines, ITodoRepository todos)
{
    public async Task<ErrorOr<FocusSubject>> LoadAsync(FocusTarget target, DateOnly date, CancellationToken cancellationToken)
    {
        switch (target.Kind)
        {
            case FocusTargetKind.Routine:
                var routine = await routines.GetByIdAsync(new RoutineId(target.Id), cancellationToken);
                return routine is null || routine.IsDeleted
                    ? RoutineErrors.NotFound
                    : new RoutineFocusSubject(routine, date, routines);

            case FocusTargetKind.Todo:
            default:
                var todo = await todos.GetByIdAsync(new TodoId(target.Id), cancellationToken);
                return todo is null || todo.IsDeleted
                    ? TodoErrors.NotFound
                    : new TodoFocusSubject(todo, todos);
        }
    }
}
