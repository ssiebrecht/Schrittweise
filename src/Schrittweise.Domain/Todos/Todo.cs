using ErrorOr;
using Schrittweise.Domain.Common;

namespace Schrittweise.Domain.Todos;

/// <summary>A one-off task with steps, done whenever it suits.</summary>
public sealed class Todo : AggregateRoot<TodoId>
{
    private readonly List<TodoStep> _steps;

    private Todo(
        TodoId id,
        string name,
        FocusMode focusMode,
        List<TodoStep> steps,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt,
        DateTimeOffset? deletedAt)
        : base(id)
    {
        Name = name;
        FocusMode = focusMode;
        _steps = steps;
        CreatedAt = createdAt;
        CompletedAt = completedAt;
        DeletedAt = deletedAt;
    }

    public string Name { get; private set; }

    public FocusMode FocusMode { get; private set; }

    public IReadOnlyList<TodoStep> Steps => _steps;

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsCompleted => CompletedAt is not null;

    public bool IsDeleted => DeletedAt is not null;

    public int TotalMinutes => _steps.Sum(s => s.DurationMinutes ?? 0);

    public StepProgress Progress => new(
        _steps.Count,
        _steps.Count(s => s.State == StepState.Done),
        _steps.Count(s => s.State == StepState.Skipped));

    public bool AllStepsDone => _steps.Count > 0 && _steps.TrueForAll(s => s.IsDone);

    public static ErrorOr<Todo> Create(string name, FocusMode focusMode, IReadOnlyList<StepDraft> steps, DateTimeOffset now)
    {
        var validated = Validate(name, focusMode, steps);
        if (validated.IsError)
        {
            return validated.Errors;
        }

        var stepEntities = steps
            .Select(s => new TodoStep(StepId.New(), s.Title.Trim(), s.DurationMinutes, StepState.Open))
            .ToList();

        return new Todo(TodoId.New(), validated.Value, focusMode, stepEntities, now, null, null);
    }

    /// <summary>Rebuilds a TODO from storage without validation.</summary>
    internal static Todo Rehydrate(
        TodoId id,
        string name,
        FocusMode focusMode,
        IEnumerable<TodoStep> steps,
        DateTimeOffset createdAt,
        DateTimeOffset? completedAt,
        DateTimeOffset? deletedAt) =>
        new(id, name, focusMode, steps.ToList(), createdAt, completedAt, deletedAt);

    public ErrorOr<Updated> Update(string name, FocusMode focusMode, IReadOnlyList<StepDraft> steps)
    {
        if (IsDeleted)
        {
            return TodoErrors.AlreadyDeleted;
        }

        var validated = Validate(name, focusMode, steps);
        if (validated.IsError)
        {
            return validated.Errors;
        }

        var existing = _steps.ToDictionary(s => s.Id);
        var newSteps = new List<TodoStep>(steps.Count);
        foreach (var draft in steps)
        {
            var title = draft.Title.Trim();
            if (draft.Id is { } id && existing.Remove(id, out var step))
            {
                step.Change(title, draft.DurationMinutes);
                newSteps.Add(step);
            }
            else
            {
                newSteps.Add(new TodoStep(StepId.New(), title, draft.DurationMinutes, StepState.Open));
            }
        }

        Name = validated.Value;
        FocusMode = focusMode;
        _steps.Clear();
        _steps.AddRange(newSteps);

        // A new open step means the TODO is not finished anymore.
        if (IsCompleted && !AllStepsDone)
        {
            CompletedAt = null;
        }

        return Result.Updated;
    }

    public TodoStep? FindStep(StepId stepId) => _steps.Find(s => s.Id == stepId);

    public TodoStep? FirstOpenStep() => _steps.Find(s => s.State == StepState.Open);

    /// <summary>Next open step after <paramref name="current"/>, wrapping around to the start.</summary>
    public TodoStep? NextOpenStepAfter(StepId current)
    {
        var index = _steps.FindIndex(s => s.Id == current);
        for (var i = 1; i <= _steps.Count; i++)
        {
            var step = _steps[(index + i + _steps.Count) % _steps.Count];
            if (step.State == StepState.Open)
            {
                return step;
            }
        }

        return null;
    }

    public ErrorOr<StepState> ToggleStep(StepId stepId)
    {
        var step = FindStep(stepId);
        if (step is null)
        {
            return TodoErrors.StepNotFound;
        }

        var next = step.IsDone ? StepState.Open : StepState.Done;
        return SetStepState(stepId, next).Then(_ => next);
    }

    public ErrorOr<Success> MarkStepDone(StepId stepId) => SetStepState(stepId, StepState.Done);

    public ErrorOr<Success> ReopenStep(StepId stepId) => SetStepState(stepId, StepState.Open);

    public ErrorOr<Success> Complete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return TodoErrors.AlreadyDeleted;
        }

        if (IsCompleted)
        {
            return TodoErrors.AlreadyCompleted;
        }

        if (!AllStepsDone)
        {
            return TodoErrors.StepsOpen;
        }

        CompletedAt = now;
        return Result.Success;
    }

    public void Reopen() => CompletedAt = null;

    public ErrorOr<Deleted> Delete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return TodoErrors.AlreadyDeleted;
        }

        DeletedAt = now;
        return Result.Deleted;
    }

    public void Restore() => DeletedAt = null;

    private ErrorOr<Success> SetStepState(StepId stepId, StepState state)
    {
        if (IsDeleted)
        {
            return TodoErrors.AlreadyDeleted;
        }

        var step = FindStep(stepId);
        if (step is null)
        {
            return TodoErrors.StepNotFound;
        }

        step.State = state;
        if (IsCompleted && state != StepState.Done)
        {
            CompletedAt = null;
        }

        return Result.Success;
    }

    private static ErrorOr<string> Validate(string name, FocusMode focusMode, IReadOnlyList<StepDraft> steps)
    {
        var errors = new List<Error>();
        var normalizedName = StepRules.NormalizeName(name);
        StepRules.ValidateName(TodoErrors.Aggregate, normalizedName, TodoErrors.NameRequiredMessage, errors);
        StepRules.ValidateSteps(TodoErrors.Aggregate, steps, durationRequired: focusMode == FocusMode.StepByStep, errors);
        return errors.Count > 0 ? errors : normalizedName;
    }
}
