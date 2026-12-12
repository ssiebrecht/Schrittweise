using ErrorOr;
using MediatR;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Application.Todos;

public sealed record CreateTodoCommand(string Name, FocusMode FocusMode, IReadOnlyList<StepInput> Steps)
    : IRequest<ErrorOr<Guid>>;

internal sealed class CreateTodoHandler(ITodoRepository todos, TimeProvider time)
    : IRequestHandler<CreateTodoCommand, ErrorOr<Guid>>
{
    public async Task<ErrorOr<Guid>> Handle(CreateTodoCommand request, CancellationToken cancellationToken)
    {
        var todo = Todo.Create(request.Name, request.FocusMode, request.Steps.ToDrafts(), time.Now());
        if (todo.IsError)
        {
            return todo.Errors;
        }

        await todos.AddAsync(todo.Value, cancellationToken);
        return todo.Value.Id.Value;
    }
}

public sealed record UpdateTodoCommand(Guid Id, string Name, FocusMode FocusMode, IReadOnlyList<StepInput> Steps)
    : IRequest<ErrorOr<Updated>>;

internal sealed class UpdateTodoHandler(ITodoRepository todos, IFocusSessionRepository sessions)
    : IRequestHandler<UpdateTodoCommand, ErrorOr<Updated>>
{
    public async Task<ErrorOr<Updated>> Handle(UpdateTodoCommand request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null || todo.IsDeleted)
        {
            return TodoErrors.NotFound;
        }

        var previousMode = todo.FocusMode;
        var result = todo.Update(request.Name, request.FocusMode, request.Steps.ToDrafts());
        if (result.IsError)
        {
            return result.Errors;
        }

        await todos.UpdateAsync(todo, cancellationToken);

        var target = FocusTarget.For(todo.Id);
        var session = await sessions.GetAsync(target, cancellationToken);
        if (session is not null &&
            (previousMode != todo.FocusMode ||
             session.CurrentStepId is { } stepId && todo.FindStep(stepId) is null))
        {
            await sessions.RemoveAsync(target, cancellationToken);
        }

        return result.Value;
    }
}

public sealed record DeleteTodoCommand(Guid Id) : IRequest<ErrorOr<DeletedItem>>;

internal sealed class DeleteTodoHandler(ITodoRepository todos, IFocusSessionRepository sessions, TimeProvider time)
    : IRequestHandler<DeleteTodoCommand, ErrorOr<DeletedItem>>
{
    public async Task<ErrorOr<DeletedItem>> Handle(DeleteTodoCommand request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null)
        {
            return TodoErrors.NotFound;
        }

        var result = todo.Delete(time.Now());
        if (result.IsError)
        {
            return result.Errors;
        }

        await todos.UpdateAsync(todo, cancellationToken);
        await sessions.RemoveAsync(FocusTarget.For(todo.Id), cancellationToken);
        return new DeletedItem(todo.Id.Value, todo.Name);
    }
}

public sealed record RestoreTodoCommand(Guid Id) : IRequest<ErrorOr<Success>>;

internal sealed class RestoreTodoHandler(ITodoRepository todos) : IRequestHandler<RestoreTodoCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(RestoreTodoCommand request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null)
        {
            return TodoErrors.NotFound;
        }

        todo.Restore();
        await todos.UpdateAsync(todo, cancellationToken);
        return Result.Success;
    }
}

public sealed record ToggleTodoStepCommand(Guid Id, Guid StepId) : IRequest<ErrorOr<StepState>>;

internal sealed class ToggleTodoStepHandler(ITodoRepository todos) : IRequestHandler<ToggleTodoStepCommand, ErrorOr<StepState>>
{
    public async Task<ErrorOr<StepState>> Handle(ToggleTodoStepCommand request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null || todo.IsDeleted)
        {
            return TodoErrors.NotFound;
        }

        var result = todo.ToggleStep(new StepId(request.StepId));
        if (!result.IsError)
        {
            await todos.UpdateAsync(todo, cancellationToken);
        }

        return result;
    }
}

public sealed record CompleteTodoCommand(Guid Id) : IRequest<ErrorOr<Success>>;

internal sealed class CompleteTodoHandler(ITodoRepository todos, IFocusSessionRepository sessions, TimeProvider time)
    : IRequestHandler<CompleteTodoCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(CompleteTodoCommand request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null || todo.IsDeleted)
        {
            return TodoErrors.NotFound;
        }

        var result = todo.Complete(time.Now());
        if (result.IsError)
        {
            return result.Errors;
        }

        await todos.UpdateAsync(todo, cancellationToken);
        await sessions.RemoveAsync(FocusTarget.For(todo.Id), cancellationToken);
        return result.Value;
    }
}

public sealed record ReopenTodoCommand(Guid Id) : IRequest<ErrorOr<Success>>;

internal sealed class ReopenTodoHandler(ITodoRepository todos) : IRequestHandler<ReopenTodoCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> Handle(ReopenTodoCommand request, CancellationToken cancellationToken)
    {
        var todo = await todos.GetByIdAsync(new TodoId(request.Id), cancellationToken);
        if (todo is null || todo.IsDeleted)
        {
            return TodoErrors.NotFound;
        }

        todo.Reopen();
        await todos.UpdateAsync(todo, cancellationToken);
        return Result.Success;
    }
}
