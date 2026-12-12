using Schrittweise.Application.Common;
using Schrittweise.Application.Tests.Support;
using Schrittweise.Application.Todos;
using Schrittweise.Domain.Common;

namespace Schrittweise.Application.Tests.Todos;

public sealed class TodoFeatureTests
{
    [Fact]
    public async Task CreateTodo_AppearsInTheOpenList()
    {
        using var app = TestApp.At(12);

        var id = await app.CreateTodoAsync("Wäsche waschen");

        var list = await app.Send(new GetTodosQuery());
        var item = Assert.Single(list.Open);
        Assert.Equal(id, item.Id);
        Assert.Equal("Wäsche waschen", item.Name);
        Assert.Equal(2, item.StepCount);
        Assert.Equal(0, item.DoneCount);
        Assert.Empty(list.Done);
    }

    [Fact]
    public async Task CreateTodo_StepByStepWithoutMinutes_IsRejected()
    {
        using var app = TestApp.At(12);

        var result = await app.Send(new CreateTodoCommand("Paket", FocusMode.StepByStep, TestApp.Steps(("Packen", null))));

        ErrorAssert.HasError(result, "Todo.Steps.Duration");
        Assert.Empty(await app.Todos.GetAllAsync());
    }

    [Fact]
    public async Task CompleteTodo_NeedsAllStepsDone_ThenMovesToDone_AndReopenMovesItBack()
    {
        using var app = TestApp.At(12);
        var id = await app.CreateTodoAsync("Wäsche waschen");

        ErrorAssert.HasError(await app.Send(new CompleteTodoCommand(id)), "Todo.Steps.Open");

        await app.CompleteTodoStepsAsync(id);
        ErrorAssert.Success(await app.Send(new CompleteTodoCommand(id)));

        var list = await app.Send(new GetTodosQuery());
        Assert.Empty(list.Open);
        Assert.Equal(new DoneTodoItem(id, "Wäsche waschen"), Assert.Single(list.Done));
        Assert.True(ErrorAssert.Success(await app.Send(new GetTodoDetailQuery(id))).IsCompleted);

        ErrorAssert.Success(await app.Send(new ReopenTodoCommand(id)));

        list = await app.Send(new GetTodosQuery());
        Assert.Equal(id, Assert.Single(list.Open).Id);
        Assert.Empty(list.Done);
    }

    [Fact]
    public async Task DeleteTodo_HidesIt_AndRestoreBringsItBack()
    {
        using var app = TestApp.At(12);
        var id = await app.CreateTodoAsync("Wäsche waschen");

        var deleted = ErrorAssert.Success(await app.Send(new DeleteTodoCommand(id)));

        Assert.Equal(new DeletedItem(id, "Wäsche waschen"), deleted);
        Assert.Empty((await app.Send(new GetTodosQuery())).Open);
        ErrorAssert.HasError(await app.Send(new GetTodoDetailQuery(id)), "Todo.NotFound");
        ErrorAssert.HasError(await app.Send(new DeleteTodoCommand(id)), "Todo.Deleted");

        ErrorAssert.Success(await app.Send(new RestoreTodoCommand(id)));

        Assert.Equal(id, Assert.Single((await app.Send(new GetTodosQuery())).Open).Id);
    }
}
