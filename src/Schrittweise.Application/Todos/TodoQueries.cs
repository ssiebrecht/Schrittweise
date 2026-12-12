using ErrorOr;
using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Application.Todos;

public sealed record OpenTodoItem(Guid Id, string Name, int StepCount, int DoneCount, IReadOnlyList<StepState> StepStates);

public sealed record DoneTodoItem(Guid Id, string Name);

public sealed record TodoList(IReadOnlyList<OpenTodoItem> Open, IReadOnlyList<DoneTodoItem> Done);

public sealed record GetTodosQuery : IRequest<TodoList>;

internal sealed class GetTodosHandler(ITodoRepository todos) : IRequestHandler<GetTodosQuery, TodoList>
{
    /// <summary>Only the most recent ones: the list should stay calm.</summary>
    public const int DoneShown = 20;

    public async Task<TodoList> Handle(GetTodosQuery request, CancellationToken cancellationToken)
    {
        var all = (await todos.GetAllAsync(cancellationToken)).Where(t => !t.IsDeleted).ToList();

        var open = all
            .Where(t => !t.IsCompleted)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new OpenTodoItem(
                t.Id.Value,
                t.Name,
                t.Steps.Count,
                t.Progress.Done,
                t.Steps.Select(s => s.State).ToList()))
            .ToList();

        var done = all
            .Where(t => t.IsCompleted)
            .OrderByDescending(t => t.CompletedAt)
            .Take(DoneShown)
            .Select(t => new DoneTodoItem(t.Id.Value, t.Name))
            .ToList();

        return new TodoList(open, done);
    }
}

public sealed record TodoDetail(
    Guid Id,
    string Name,
    FocusMode FocusMode,
    IReadOnlyList<StepItem> Steps,
    int DoneCount,
    bool AllStepsDone,
    bool IsCompleted,
    bool HasActiveFocus);

public sealed record GetTodoDetailQuery(Guid Id) : IRequest<ErrorOr<TodoDetail>>;

internal sealed class GetTodoDetailHandler(ITodoRepository todos, IFocusSessionRepository sessions)
    : IRequestHandler<GetTodoDetailQuery, ErrorOr<TodoDetail>>
{
    public async Task<ErrorOr<TodoDetail>> Handle(GetTodoDetailQuery request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null || todo.IsDeleted)
        {
            return TodoErrors.NotFound;
        }

        var session = await sessions.GetAsync(FocusTarget.For(todo.Id), cancellationToken);
        return new TodoDetail(
            todo.Id.Value,
            todo.Name,
            todo.FocusMode,
            todo.Steps.Select(s => new StepItem(s.Id.Value, s.Title, s.DurationMinutes, s.State)).ToList(),
            todo.Progress.Done,
            todo.AllStepsDone,
            todo.IsCompleted,
            session is { IsFinished: false });
    }
}

public sealed record TodoForm(Guid? Id, string Name, FocusMode FocusMode, IReadOnlyList<StepInput> Steps);

public sealed record GetTodoFormQuery(Guid Id) : IRequest<ErrorOr<TodoForm>>;

internal sealed class GetTodoFormHandler(ITodoRepository todos) : IRequestHandler<GetTodoFormQuery, ErrorOr<TodoForm>>
{
    public async Task<ErrorOr<TodoForm>> Handle(GetTodoFormQuery request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null || todo.IsDeleted)
        {
            return TodoErrors.NotFound;
        }

        return new TodoForm(
            todo.Id.Value,
            todo.Name,
            todo.FocusMode,
            todo.Steps.Select(s => new StepInput(s.Id.Value, s.Title, s.DurationMinutes)).ToList());
    }
}

public static class TodoDefaults
{
    public static TodoForm NewForm() => new(null, string.Empty, FocusMode.Pomodoro, [new StepInput(null, string.Empty, null)]);
}
