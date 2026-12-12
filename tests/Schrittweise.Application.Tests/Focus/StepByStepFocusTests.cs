using Schrittweise.Application.Focus;
using Schrittweise.Application.Routines;
using Schrittweise.Application.Tests.Support;
using Schrittweise.Application.Todos;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;

namespace Schrittweise.Application.Tests.Focus;

public sealed class StepByStepFocusTests
{
    private static async Task<(Guid Id, FocusTarget Target)> StartMorningRoutineAsync(TestApp app)
    {
        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        ErrorAssert.Success(await app.Send(new StartFocusCommand(FocusTargetKind.Routine, id)));
        return (id, FocusTarget.For(new RoutineId(id)));
    }

    private static async Task<FocusState> StateAsync(TestApp app, FocusTarget target) =>
        ErrorAssert.Success(await app.Send(new GetFocusStateQuery(target)));

    [Fact]
    public async Task StartFocus_Twice_KeepsTheRunningSession()
    {
        using var app = TestApp.At(7);
        var (_, target) = await StartMorningRoutineAsync(app);

        app.AdvanceMinutes(2);
        ErrorAssert.Success(await app.Send(new StartFocusCommand(target.Kind, target.Id)));

        var state = await StateAsync(app, target);
        Assert.Equal(FocusMode.StepByStep, state.Mode);
        Assert.Equal(1, state.CurrentStepNumber);
        Assert.Equal("Aufstehen", state.CurrentStepTitle);
        Assert.Equal(TimeSpan.FromMinutes(5), state.Duration);
        Assert.Equal(TimeSpan.FromMinutes(3), state.Remaining);
        Assert.Equal(new ActiveFocus(target, "Morgenroutine", IsPaused: false), Assert.Single(await app.Send(new GetActiveFocusQuery())));
    }

    [Fact]
    public async Task StartFocus_OnANewDay_StartsAFreshRoutineSession()
    {
        using var app = TestApp.At(7);
        var (_, target) = await StartMorningRoutineAsync(app);

        app.AdvanceMinutes(24 * 60);
        ErrorAssert.Success(await app.Send(new StartFocusCommand(target.Kind, target.Id)));

        var session = await app.Sessions.GetAsync(target);
        Assert.NotNull(session);
        Assert.Equal(TestApp.Friday.AddDays(1), session.Date);
        Assert.Equal(TimeSpan.FromMinutes(5), (await StateAsync(app, target)).Remaining);
    }

    [Fact]
    public async Task StartFocus_ForAMissingRoutine_ReturnsNotFound()
    {
        using var app = TestApp.At(7);

        ErrorAssert.HasError(await app.Send(new StartFocusCommand(FocusTargetKind.Routine, Guid.NewGuid())), "Routine.NotFound");
    }

    [Fact]
    public async Task CompletingEveryStep_FinishesTheSession_AndCompletesTheRoutineForToday()
    {
        using var app = TestApp.At(7);
        await app.CreateRoutineAsync("Abendroutine", new TimeOnly(21, 30));
        var (id, target) = await StartMorningRoutineAsync(app);

        ErrorAssert.Success(await app.Send(new CompleteCurrentStepCommand(target)));

        var state = await StateAsync(app, target);
        Assert.Equal(2, state.CurrentStepNumber);
        Assert.Equal("Duschen", state.CurrentStepTitle);
        Assert.Equal(TimeSpan.FromMinutes(15), state.Remaining);
        Assert.Equal(1, state.DoneCount);

        ErrorAssert.Success(await app.Send(new CompleteCurrentStepCommand(target)));

        state = await StateAsync(app, target);
        Assert.True(state.IsFinished);
        Assert.True(state.AllStepsDone);
        Assert.Equal(2, state.DoneCount);
        Assert.Null(state.CurrentStepTitle);
        Assert.Equal("Abendroutine um 21:30", state.NextUp);

        var detail = ErrorAssert.Success(await app.Send(new GetRoutineDetailQuery(id)));
        Assert.True(detail.IsCompleteToday);
        Assert.False(detail.HasActiveFocus);
        Assert.Equal(TimelineStatus.Done, (await app.Send(new GetDayOverviewQuery())).Entries[0].Status);
        ErrorAssert.HasError(await app.Send(new CompleteCurrentStepCommand(target)), "Focus.Finished");
    }

    [Fact]
    public async Task SkippingARoutineStep_MarksItSkipped_AndMovesOn()
    {
        using var app = TestApp.At(7);
        var (id, target) = await StartMorningRoutineAsync(app);

        ErrorAssert.Success(await app.Send(new SkipCurrentStepCommand(target)));

        var state = await StateAsync(app, target);
        Assert.Equal("Duschen", state.CurrentStepTitle);
        Assert.Equal(1, state.SkippedCount);

        ErrorAssert.Success(await app.Send(new CompleteCurrentStepCommand(target)));

        Assert.True((await StateAsync(app, target)).IsFinished);
        var detail = ErrorAssert.Success(await app.Send(new GetRoutineDetailQuery(id)));
        Assert.Equal(new[] { StepState.Skipped, StepState.Done }, detail.Steps.Select(s => s.State));
        Assert.True(detail.IsCompleteToday);
    }

    [Fact]
    public async Task Overtime_Extend_PauseAndResume_AreComputedFromTheClock()
    {
        using var app = TestApp.At(7);
        var (_, target) = await StartMorningRoutineAsync(app);

        app.AdvanceMinutes(7);
        var state = await StateAsync(app, target);
        Assert.True(state.IsOvertime);
        Assert.Equal(TimeSpan.Zero, state.Remaining);
        Assert.Equal(TimeSpan.FromMinutes(2), state.Overtime);

        ErrorAssert.Success(await app.Send(new ExtendCurrentStepCommand(target)));
        state = await StateAsync(app, target);
        Assert.False(state.IsOvertime);
        Assert.Equal(TimeSpan.FromMinutes(10), state.Duration);
        Assert.Equal(TimeSpan.FromMinutes(3), state.Remaining);

        ErrorAssert.Success(await app.Send(new PauseFocusCommand(target)));
        app.AdvanceMinutes(30);
        state = await StateAsync(app, target);
        Assert.True(state.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(3), state.Remaining);

        ErrorAssert.Success(await app.Send(new ResumeFocusCommand(target)));
        app.AdvanceMinutes(1);
        state = await StateAsync(app, target);
        Assert.False(state.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(2), state.Remaining);
    }

    [Fact]
    public async Task StepByStepTodo_CompletingTheLastStep_CompletesTheTodo()
    {
        using var app = TestApp.At(12);
        var id = await app.CreateTodoAsync("Paket", FocusMode.StepByStep, TestApp.Steps(("Packen", 10), ("Zur Post", 20)));
        var target = FocusTarget.For(new TodoId(id));
        ErrorAssert.Success(await app.Send(new StartFocusCommand(FocusTargetKind.Todo, id)));

        ErrorAssert.Success(await app.Send(new CompleteCurrentStepCommand(target)));
        ErrorAssert.Success(await app.Send(new CompleteCurrentStepCommand(target)));

        Assert.True((await StateAsync(app, target)).IsFinished);
        Assert.True(ErrorAssert.Success(await app.Send(new GetTodoDetailQuery(id))).IsCompleted);
        Assert.Equal(id, Assert.Single((await app.Send(new GetTodosQuery())).Done).Id);
    }
}
