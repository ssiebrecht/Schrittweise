using Schrittweise.Application.Focus;
using Schrittweise.Application.Settings;
using Schrittweise.Application.Tests.Support;
using Schrittweise.Application.Todos;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;

namespace Schrittweise.Application.Tests.Focus;

/// <summary>Pomodoro focus on a TODO with the default settings (25 / 5 / 15, long break after 4).</summary>
public sealed class PomodoroFocusTests
{
    private static async Task<(Guid Id, FocusTarget Target)> StartLaundryAsync(TestApp app)
    {
        var id = await app.CreateTodoAsync("Wäsche waschen");
        ErrorAssert.Success(await app.Send(new StartFocusCommand(FocusTargetKind.Todo, id)));
        return (id, FocusTarget.For(new TodoId(id)));
    }

    private static async Task<FocusState> StateAsync(TestApp app, FocusTarget target) =>
        ErrorAssert.Success(await app.Send(new GetFocusStateQuery(target)));

    private static async Task<bool> TickAsync(TestApp app, FocusTarget target) =>
        ErrorAssert.Success(await app.Send(new TickFocusCommand(target)));

    [Fact]
    public async Task Tick_ChangesToTheShortBreakOnceTheFocusPhaseIsOver()
    {
        using var app = TestApp.At(12);
        var (_, target) = await StartLaundryAsync(app);

        var state = await StateAsync(app, target);
        Assert.Equal(FocusMode.Pomodoro, state.Mode);
        Assert.Equal(PomodoroPhase.Focus, state.Phase);
        Assert.Equal(TimeSpan.FromMinutes(25), state.Remaining);
        Assert.Equal(1, state.PhaseNumber);
        Assert.Equal(4, state.PhasesPerRound);

        app.AdvanceMinutes(24);
        Assert.False(await TickAsync(app, target));

        app.AdvanceMinutes(1);
        Assert.True(await TickAsync(app, target));
        Assert.False(await TickAsync(app, target));

        state = await StateAsync(app, target);
        Assert.Equal(PomodoroPhase.ShortBreak, state.Phase);
        Assert.True(state.IsBreak);
        Assert.Equal(TimeSpan.FromMinutes(5), state.Remaining);
        Assert.Equal(2, state.PhaseNumber);
    }

    [Fact]
    public async Task Tick_AfterALongAbsence_CatchesUpToTheLongBreak()
    {
        using var app = TestApp.At(12);
        var (_, target) = await StartLaundryAsync(app);

        app.AdvanceMinutes(120);
        Assert.True(await TickAsync(app, target));

        var state = await StateAsync(app, target);
        Assert.Equal(PomodoroPhase.LongBreak, state.Phase);
        Assert.Equal(TimeSpan.FromMinutes(10), state.Remaining);
    }

    [Fact]
    public async Task PausedPomodoro_DoesNotChangeThePhase()
    {
        using var app = TestApp.At(12);
        var (_, target) = await StartLaundryAsync(app);

        app.AdvanceMinutes(10);
        ErrorAssert.Success(await app.Send(new PauseFocusCommand(target)));
        app.AdvanceMinutes(60);

        Assert.False(await TickAsync(app, target));
        var state = await StateAsync(app, target);
        Assert.True(state.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(15), state.Remaining);

        ErrorAssert.Success(await app.Send(new ResumeFocusCommand(target)));
        app.AdvanceMinutes(15);

        Assert.True(await TickAsync(app, target));
        Assert.Equal(PomodoroPhase.ShortBreak, (await StateAsync(app, target)).Phase);
    }

    [Fact]
    public async Task SkipBreak_StartsTheNextFocusPhaseRightAway()
    {
        using var app = TestApp.At(12);
        var (_, target) = await StartLaundryAsync(app);

        ErrorAssert.HasError(await app.Send(new SkipBreakCommand(target)), "Focus.Phase");

        // No tick in between: skipping catches up with the break first.
        app.AdvanceMinutes(26);
        ErrorAssert.Success(await app.Send(new SkipBreakCommand(target)));

        var state = await StateAsync(app, target);
        Assert.Equal(PomodoroPhase.Focus, state.Phase);
        Assert.Equal(TimeSpan.FromMinutes(25), state.Remaining);
        Assert.Equal(2, state.PhaseNumber);
    }

    [Fact]
    public async Task StartFocus_UsesThePomodoroSettingsOfTheUser()
    {
        using var app = TestApp.At(12);
        ErrorAssert.Success(await app.Send(new SetPomodoroValueCommand(PomodoroField.Focus, 50)));

        var (_, target) = await StartLaundryAsync(app);

        Assert.Equal(TimeSpan.FromMinutes(50), (await StateAsync(app, target)).Duration);
    }

    [Fact]
    public async Task FinishFocus_OnATodo_NeedsAllStepsDone_ThenCompletesIt()
    {
        using var app = TestApp.At(12);
        var (id, target) = await StartLaundryAsync(app);

        ErrorAssert.HasError(await app.Send(new FinishFocusCommand(target)), "Focus.Steps.Open");

        foreach (var step in (await StateAsync(app, target)).Steps)
        {
            Assert.Equal(StepState.Done, ErrorAssert.Success(await app.Send(new ToggleFocusStepCommand(target, step.Id))));
        }

        ErrorAssert.Success(await app.Send(new FinishFocusCommand(target)));

        Assert.True((await StateAsync(app, target)).IsFinished);
        Assert.True(ErrorAssert.Success(await app.Send(new GetTodoDetailQuery(id))).IsCompleted);
        Assert.Equal(id, Assert.Single((await app.Send(new GetTodosQuery())).Done).Id);

        ErrorAssert.Success(await app.Send(new EndFocusCommand(target)));
        ErrorAssert.HasError(await app.Send(new GetFocusStateQuery(target)), "Focus.NotFound");
    }

    [Fact]
    public async Task StartFocus_AfterAFinishedSessionWasLeftBehind_StartsOver()
    {
        using var app = TestApp.At(12);
        var (id, target) = await StartLaundryAsync(app);
        foreach (var step in (await StateAsync(app, target)).Steps)
        {
            ErrorAssert.Success(await app.Send(new ToggleFocusStepCommand(target, step.Id)));
        }

        ErrorAssert.Success(await app.Send(new FinishFocusCommand(target)));
        ErrorAssert.Success(await app.Send(new ReopenTodoCommand(id)));
        app.AdvanceMinutes(30);

        ErrorAssert.Success(await app.Send(new StartFocusCommand(FocusTargetKind.Todo, id)));

        var state = await StateAsync(app, target);
        Assert.False(state.IsFinished);
        Assert.Equal(PomodoroPhase.Focus, state.Phase);
        Assert.Equal(TimeSpan.FromMinutes(25), state.Remaining);
    }
}
