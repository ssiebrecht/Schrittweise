using Schrittweise.Application.Focus;
using Schrittweise.Application.Routines;
using Schrittweise.Application.Startup;
using Schrittweise.Application.Tests.Support;
using Schrittweise.Application.Todos;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;

namespace Schrittweise.Application.Tests.Startup;

public sealed class InitializeAppTests
{
    [Fact]
    public async Task InitializeApp_PurgesDeletedItemsAndStaleFocusSessions()
    {
        using var app = TestApp.At(7);
        var routine = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        var deletedRoutine = await app.CreateRoutineAsync("Alt", new TimeOnly(8, 0));
        var todo = await app.CreateTodoAsync("Bleibt");
        var deletedTodo = await app.CreateTodoAsync("Weg damit");
        await app.Send(new DeleteRoutineCommand(deletedRoutine));
        await app.Send(new DeleteTodoCommand(deletedTodo));
        await app.Send(new StartFocusCommand(FocusTargetKind.Routine, routine));
        await app.Send(new StartFocusCommand(FocusTargetKind.Todo, todo));
        app.AdvanceMinutes(24 * 60);

        await app.Send(new InitializeAppCommand());

        Assert.Equal(routine, Assert.Single(await app.Routines.GetAllAsync()).Id.Value);
        Assert.Equal(todo, Assert.Single(await app.Todos.GetAllAsync()).Id.Value);

        // Yesterday's routine timer is stale; a TODO timer may continue on another day.
        Assert.Equal(FocusTarget.For(new TodoId(todo)), Assert.Single(await app.Sessions.GetAllAsync()).Target);
    }

    [Theory]
    [InlineData(30, 1)]
    [InlineData(31, 0)]
    public async Task InitializeApp_ForgetsRoutineHistoryOlderThan30Days(int daysLater, int expectedDays)
    {
        using var app = TestApp.At(7);
        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        await app.CompleteRoutineTodayAsync(id);
        app.AdvanceMinutes(daysLater * 24 * 60);

        await app.Send(new InitializeAppCommand());

        var routine = await app.Routines.GetByIdAsync(new RoutineId(id));
        Assert.NotNull(routine);
        Assert.Equal(expectedDays, routine.Days.Count);
    }
}
