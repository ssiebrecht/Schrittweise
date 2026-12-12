using Schrittweise.Application.Routines;
using Schrittweise.Application.Tests.Support;
using Schrittweise.Domain.Common;
using static Schrittweise.Application.Routines.TimelineStatus;

namespace Schrittweise.Application.Tests.Routines;

public sealed class DayOverviewTests
{
    private static async Task<TimelineStatus[]> StatusesAsync(TestApp app) =>
        (await app.Send(new GetDayOverviewQuery())).Entries.Select(e => e.Status).ToArray();

    [Fact]
    public async Task Timeline_ShowsDoneMissedCurrentSkippedAndUpcoming()
    {
        using var app = TestApp.At(12);
        var morning = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        await app.CreateRoutineAsync("Vormittag", new TimeOnly(9, 0));
        await app.CreateRoutineAsync("Mittagsroutine", new TimeOnly(11, 30));
        var afternoon = await app.CreateRoutineAsync("Nachmittag", new TimeOnly(15, 0));
        await app.CreateRoutineAsync("Abendroutine", new TimeOnly(21, 30));
        await app.CompleteRoutineTodayAsync(morning);
        ErrorAssert.Success(await app.Send(new SkipRoutineTodayCommand(afternoon)));

        var overview = await app.Send(new GetDayOverviewQuery());

        Assert.Equal(
            new[] { "Morgenroutine", "Vormittag", "Mittagsroutine", "Nachmittag", "Abendroutine" },
            overview.Entries.Select(e => e.Name));
        Assert.Equal(new[] { Done, Missed, Current, Skipped, Upcoming }, overview.Entries.Select(e => e.Status));
        Assert.Equal(2, overview.Entries[0].DoneCount);
        Assert.Equal(new[] { StepState.Done, StepState.Done }, overview.Entries[0].StepStates);
    }

    [Fact]
    public async Task Timeline_MovesCurrentAlongAsTimePasses()
    {
        using var app = TestApp.At(6);
        await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        await app.CreateRoutineAsync("Mittagsroutine", new TimeOnly(12, 30));

        Assert.Equal(new[] { Upcoming, Upcoming }, await StatusesAsync(app));

        app.AdvanceMinutes(60); // 07:00
        Assert.Equal(new[] { Current, Upcoming }, await StatusesAsync(app));

        app.AdvanceMinutes(5 * 60 + 30); // 12:30
        Assert.Equal(new[] { Missed, Current }, await StatusesAsync(app));
    }

    [Fact]
    public async Task Timeline_DrawsAnActiveLineFromDoneToCurrent()
    {
        using var app = TestApp.At(10);
        var morning = await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0));
        await app.CreateRoutineAsync("Vormittag", new TimeOnly(9, 0));
        await app.CreateRoutineAsync("Abendroutine", new TimeOnly(21, 30));
        await app.CompleteRoutineTodayAsync(morning);

        var entries = (await app.Send(new GetDayOverviewQuery())).Entries;

        Assert.False(entries[0].LineAbove);
        Assert.True(entries[0].LineBelowActive);
        Assert.True(entries[1].LineAboveActive);
        Assert.False(entries[1].LineBelowActive);
        Assert.True(entries[2].LineAbove);
        Assert.False(entries[2].LineBelow);
    }

    [Fact]
    public async Task AnotherDay_ShowsThatDaysRoutinesAsPlanned()
    {
        using var app = TestApp.At(12);
        await app.CreateRoutineAsync("Morgenroutine", new TimeOnly(7, 0), [DayOfWeek.Friday]);
        await app.CreateRoutineAsync("Wohnung putzen", new TimeOnly(10, 0), [DayOfWeek.Saturday]);

        var overview = await app.Send(new GetDayOverviewQuery(TestApp.Friday.AddDays(1)));

        Assert.False(overview.IsToday);
        Assert.Equal("Morgen", overview.Title);
        Assert.Equal("Samstag, 12. Dezember", overview.DateText);
        var entry = Assert.Single(overview.Entries);
        Assert.Equal("Wohnung putzen", entry.Name);
        Assert.Equal(Planned, entry.Status);
        Assert.Equal(7, overview.Days.Count);
        Assert.True(overview.Days[0].IsToday);
        Assert.True(overview.Days[1].IsSelected);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public async Task DateOutsideTheNextSevenDays_FallsBackToToday(int offset)
    {
        using var app = TestApp.At(12);

        var overview = await app.Send(new GetDayOverviewQuery(TestApp.Friday.AddDays(offset)));

        Assert.True(overview.IsToday);
        Assert.Equal(TestApp.Friday, overview.Date);
    }
}
