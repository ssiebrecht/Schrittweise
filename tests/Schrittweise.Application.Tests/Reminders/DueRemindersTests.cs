using Schrittweise.Application.Reminders;
using Schrittweise.Application.Routines;
using Schrittweise.Application.Settings;
using Schrittweise.Application.Tests.Support;

namespace Schrittweise.Application.Tests.Reminders;

public sealed class DueRemindersTests
{
    private static async Task<TestApp> StartWithRemindersAsync(int hour, int minute = 0)
    {
        var app = TestApp.At(hour, minute);
        await app.Send(new SetRemindersEnabledCommand(true));
        return app;
    }

    [Fact]
    public async Task RoutineWithReminder_IsDueAtItsTime()
    {
        using var app = await StartWithRemindersAsync(11, 30);
        var id = await app.CreateRoutineAsync("Mittagsroutine", new TimeOnly(11, 30));

        var reminder = Assert.Single(await app.Send(new GetDueRemindersQuery()));

        Assert.Equal(id, reminder.RoutineId);
        Assert.Equal(TestApp.Friday, reminder.Date);
        Assert.Equal("Mittagsroutine", reminder.Name);
        Assert.Equal("11:30", reminder.Time);
        Assert.Equal("Erster Schritt: Aufstehen. 2 Schritte, etwa 20 Minuten.", reminder.Body);
    }

    [Fact]
    public async Task OnlyRoutinesWithReminderDueWithinTheLastHourToday_AreReturned()
    {
        using var app = await StartWithRemindersAsync(12);
        await app.CreateRoutineAsync("Vor 90 Minuten", new TimeOnly(10, 30));
        await app.CreateRoutineAsync("Vor einer Stunde", new TimeOnly(11, 0));
        await app.CreateRoutineAsync("Jetzt", new TimeOnly(12, 0));
        await app.CreateRoutineAsync("Vor 59 Minuten", new TimeOnly(11, 1));
        await app.CreateRoutineAsync("Später", new TimeOnly(12, 30));
        await app.CreateRoutineAsync("Ohne Erinnerung", new TimeOnly(11, 30), remindAtTime: false);
        await app.CreateRoutineAsync("Nur samstags", new TimeOnly(11, 30), [DayOfWeek.Saturday]);

        var due = await app.Send(new GetDueRemindersQuery());

        Assert.Equal(new[] { "Vor 59 Minuten", "Jetzt" }, due.Select(r => r.Name));
    }

    [Fact]
    public async Task SkippedDoneOrDeletedRoutines_AreNotDue()
    {
        using var app = await StartWithRemindersAsync(12);
        var skipped = await app.CreateRoutineAsync("Ausgelassen", new TimeOnly(11, 30));
        var done = await app.CreateRoutineAsync("Erledigt", new TimeOnly(11, 30));
        var deleted = await app.CreateRoutineAsync("Gelöscht", new TimeOnly(11, 30));
        await app.CreateRoutineAsync("Offen", new TimeOnly(11, 45));
        ErrorAssert.Success(await app.Send(new SkipRoutineTodayCommand(skipped)));
        await app.CompleteRoutineTodayAsync(done);
        ErrorAssert.Success(await app.Send(new DeleteRoutineCommand(deleted)));

        var reminder = Assert.Single(await app.Send(new GetDueRemindersQuery()));

        Assert.Equal("Offen", reminder.Name);
    }

    [Fact]
    public async Task FirstStep_IsTheFirstStepStillOpen()
    {
        using var app = await StartWithRemindersAsync(12);
        var id = await app.CreateRoutineAsync("Mittagsroutine", new TimeOnly(11, 30));
        var firstStep = ErrorAssert.Success(await app.Send(new GetRoutineDetailQuery(id))).Steps[0].Id;
        ErrorAssert.Success(await app.Send(new ToggleRoutineStepCommand(id, firstStep)));

        Assert.Equal("Duschen", Assert.Single(await app.Send(new GetDueRemindersQuery())).FirstStep);
    }

    [Fact]
    public async Task WhenRemindersAreTurnedOff_NothingIsDue()
    {
        using var app = TestApp.At(11, 30);
        await app.CreateRoutineAsync("Mittagsroutine", new TimeOnly(11, 30));

        Assert.Empty(await app.Send(new GetDueRemindersQuery()));
    }
}
