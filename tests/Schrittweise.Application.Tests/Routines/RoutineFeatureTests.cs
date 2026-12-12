using Schrittweise.Application.Common;
using Schrittweise.Application.Focus;
using Schrittweise.Application.Routines;
using Schrittweise.Application.Settings;
using Schrittweise.Application.Startup;
using Schrittweise.Application.Tests.Support;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;

namespace Schrittweise.Application.Tests.Routines;

public sealed class RoutineFeatureTests
{
    private static readonly IReadOnlyList<DayOfWeek> Weekdays =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    [Fact]
    public async Task CreateRoutine_AppearsInDayOverviewAndRoutineList()
    {
        using var app = TestApp.At(6);

        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0), Weekdays);

        var overview = await app.Send(new GetDayOverviewQuery());
        Assert.True(overview.IsToday);
        Assert.Equal(TestApp.Friday, overview.Date);
        Assert.Equal("Heute", overview.Title);
        Assert.Equal("Freitag, 11. Dezember", overview.DateText);
        Assert.True(overview.HasAnyRoutine);

        var entry = Assert.Single(overview.Entries);
        Assert.Equal(id, entry.RoutineId);
        Assert.Equal("Morgenroutine", entry.Name);
        Assert.Equal("07:00", entry.Time);
        Assert.Equal(20, entry.TotalMinutes);
        Assert.Equal(2, entry.StepCount);
        Assert.Equal(TimelineStatus.Upcoming, entry.Status);

        var list = await app.Send(new GetAllRoutinesQuery());
        Assert.Equal(new RoutineListItem(id, "Morgenroutine", "07:00", "Montag bis Freitag"), Assert.Single(list.Today));
        Assert.Empty(list.OtherDays);
    }

    [Fact]
    public async Task GetAllRoutines_SplitsTodayFromOtherDays_OrderedByTime()
    {
        using var app = TestApp.At(6);
        await app.CreateRoutineAsync("Abendroutine", new TimeOnly(21, 30));
        await app.CreateRoutineAsync("Wohnung putzen", new TimeOnly(10, 0), [DayOfWeek.Saturday]);
        await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0), Weekdays);

        var list = await app.Send(new GetAllRoutinesQuery());

        Assert.Equal(new[] { "Morgenroutine", "Abendroutine" }, list.Today.Select(r => r.Name));
        Assert.Equal("Jeden Tag", list.Today[1].ScheduleText);
        var other = Assert.Single(list.OtherDays);
        Assert.Equal("Wohnung putzen", other.Name);
        Assert.Equal("Samstag", other.ScheduleText);

        var overview = await app.Send(new GetDayOverviewQuery());
        Assert.DoesNotContain(overview.Entries, e => e.Name == "Wohnung putzen");
    }

    [Fact]
    public async Task CreateRoutine_WithInvalidInput_ReturnsErrorsAndStoresNothing()
    {
        using var app = TestApp.At(6);

        var result = await app.Send(new CreateRoutineCommand("", new TimeOnly(7, 0), [], true, FocusMode.StepByStep, []));

        ErrorAssert.HasError(result, "Routine.Name.Required");
        ErrorAssert.HasError(result, "Routine.Days.Empty");
        ErrorAssert.HasError(result, "Routine.Steps.Empty");
        Assert.Empty(await app.Routines.GetAllAsync());
    }

    [Fact]
    public async Task CreateRoutine_WithReminder_AsksForNotificationsUntilThePromptWasShown()
    {
        using var app = TestApp.At(6);
        CreateRoutineCommand Command(bool remind) =>
            new("Morgenroutine", new TimeOnly(7, 0), TestApp.EveryDay, remind, FocusMode.StepByStep, TestApp.DefaultSteps);

        Assert.True(ErrorAssert.Success(await app.Send(Command(remind: true))).ShowReminderPrompt);
        Assert.False(ErrorAssert.Success(await app.Send(Command(remind: false))).ShowReminderPrompt);

        await app.Send(new MarkNotificationPromptShownCommand());

        Assert.False(ErrorAssert.Success(await app.Send(Command(remind: true))).ShowReminderPrompt);
    }

    [Fact]
    public async Task DeleteRoutine_HidesItAndEndsItsFocus_AndRestoreBringsItBack()
    {
        using var app = TestApp.At(6);
        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        ErrorAssert.Success(await app.Send(new StartFocusCommand(FocusTargetKind.Routine, id)));

        var deleted = ErrorAssert.Success(await app.Send(new DeleteRoutineCommand(id)));

        Assert.Equal(new DeletedItem(id, "Morgenroutine"), deleted);
        var overview = await app.Send(new GetDayOverviewQuery());
        Assert.Empty(overview.Entries);
        Assert.False(overview.HasAnyRoutine);
        Assert.Empty((await app.Send(new GetAllRoutinesQuery())).Today);
        ErrorAssert.HasError(await app.Send(new GetRoutineDetailQuery(id)), "Routine.NotFound");
        Assert.Empty(await app.Send(new GetActiveFocusQuery()));
        ErrorAssert.HasError(await app.Send(new DeleteRoutineCommand(id)), "Routine.Deleted");

        ErrorAssert.Success(await app.Send(new RestoreRoutineCommand(id)));

        Assert.Equal(id, Assert.Single((await app.Send(new GetDayOverviewQuery())).Entries).RoutineId);
        Assert.Equal("Morgenroutine", ErrorAssert.Success(await app.Send(new GetRoutineDetailQuery(id))).Name);
    }

    [Fact]
    public async Task RestoreRoutine_AfterTheAppWasRestarted_IsNotPossible()
    {
        using var app = TestApp.At(6);
        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        await app.Send(new DeleteRoutineCommand(id));

        await app.Send(new InitializeAppCommand());

        ErrorAssert.HasError(await app.Send(new RestoreRoutineCommand(id)), "Routine.NotFound");
    }

    [Fact]
    public async Task SkipToday_AndUndo_ChangeTheTimelineStatus()
    {
        using var app = TestApp.At(8);
        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));

        ErrorAssert.Success(await app.Send(new SkipRoutineTodayCommand(id)));

        Assert.Equal(TimelineStatus.Skipped, Assert.Single((await app.Send(new GetDayOverviewQuery())).Entries).Status);
        Assert.True(ErrorAssert.Success(await app.Send(new GetRoutineDetailQuery(id))).IsSkippedToday);

        ErrorAssert.Success(await app.Send(new UndoSkipRoutineTodayCommand(id)));

        Assert.Equal(TimelineStatus.Current, Assert.Single((await app.Send(new GetDayOverviewQuery())).Entries).Status);
    }

    [Fact]
    public async Task SkipToday_WhenNotScheduledToday_IsRejected()
    {
        using var app = TestApp.At(8);
        var id = await app.CreateRoutineAsync("Wohnung putzen", new TimeOnly(10, 0), [DayOfWeek.Saturday]);

        ErrorAssert.HasError(await app.Send(new SkipRoutineTodayCommand(id)), "Routine.Days.NotScheduled");
    }

    [Fact]
    public async Task UpdateRoutine_KeepsTodaysProgressForUnchangedSteps()
    {
        using var app = TestApp.At(8);
        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        var form = ErrorAssert.Success(await app.Send(new GetRoutineFormQuery(id)));
        var firstStep = Assert.NotNull(form.Steps[0].Id);
        ErrorAssert.Success(await app.Send(new ToggleRoutineStepCommand(id, firstStep)));

        ErrorAssert.Success(await app.Send(new UpdateRoutineCommand(
            id, "Guten Morgen", form.Time, form.Days, form.RemindAtTime, form.FocusMode,
            [form.Steps[0], new StepInput(null, "Kaffee", 5)])));

        var detail = ErrorAssert.Success(await app.Send(new GetRoutineDetailQuery(id)));
        Assert.Equal("Guten Morgen", detail.Name);
        Assert.Equal(new[] { "Aufstehen", "Kaffee" }, detail.Steps.Select(s => s.Title));
        Assert.Equal(new[] { StepState.Done, StepState.Open }, detail.Steps.Select(s => s.State));
        Assert.Equal(1, detail.DoneCount);
    }

    [Fact]
    public async Task UpdateRoutine_ChangingTheFocusMode_EndsTheRunningFocus()
    {
        using var app = TestApp.At(8);
        var id = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        await app.Send(new StartFocusCommand(FocusTargetKind.Routine, id));
        var form = ErrorAssert.Success(await app.Send(new GetRoutineFormQuery(id)));

        ErrorAssert.Success(await app.Send(new UpdateRoutineCommand(
            id, form.Name, form.Time, form.Days, form.RemindAtTime, FocusMode.Pomodoro, form.Steps)));

        ErrorAssert.HasError(await app.Send(new GetFocusStateQuery(FocusTarget.For(new RoutineId(id)))), "Focus.NotFound");
    }
}
