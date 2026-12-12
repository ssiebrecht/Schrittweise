using Schrittweise.Application.Common;
using static System.DayOfWeek;

namespace Schrittweise.Application.Tests.Common;

public sealed class GermanTests
{
    [Theory]
    [InlineData(new[] { Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday }, "Jeden Tag")]
    [InlineData(new[] { Friday, Thursday, Wednesday, Tuesday, Monday }, "Montag bis Freitag")]
    [InlineData(new[] { Sunday, Saturday }, "Am Wochenende")]
    [InlineData(new[] { Saturday }, "Samstag")]
    [InlineData(new[] { Thursday, Tuesday }, "Dienstag und Donnerstag")]
    [InlineData(new[] { Sunday, Monday }, "Montag und Sonntag")]
    [InlineData(new[] { Friday, Monday, Wednesday }, "Mo, Mi, Fr")]
    [InlineData(new[] { Monday, Tuesday, Wednesday, Thursday, Saturday }, "Mo, Di, Mi, Do, Sa")]
    [InlineData(new[] { Monday, Tuesday, Wednesday, Thursday, Friday, Saturday }, "Mo, Di, Mi, Do, Fr, Sa")]
    public void ScheduleText_DescribesTheWeekdaysMondayFirst(DayOfWeek[] days, string expected) =>
        Assert.Equal(expected, German.ScheduleText(days.ToHashSet()));

    [Theory]
    [InlineData(0, "00:00")]
    [InlineData(-5, "00:00")]
    [InlineData(59.2, "01:00")]
    [InlineData(990, "16:30")]
    [InlineData(3725, "1:02:05")]
    public void Countdown_RoundsUpToFullSeconds(double seconds, string expected) =>
        Assert.Equal(expected, German.Countdown(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(0, true, "0 Sekunden")]
    [InlineData(1, true, "1 Sekunde")]
    [InlineData(60, true, "1 Minute")]
    [InlineData(1104, true, "18 Minuten 24 Sekunden")]
    [InlineData(3900, true, "1 Stunde 5 Minuten")]
    [InlineData(7322, true, "2 Stunden 2 Minuten 2 Sekunden")]
    [InlineData(59.5, true, "1 Minute")]
    [InlineData(59.5, false, "59 Sekunden")]
    public void Spoken_UsesSingularAndPluralForms(double seconds, bool roundUp, string expected) =>
        Assert.Equal(expected, German.Spoken(TimeSpan.FromSeconds(seconds), roundUp));

    [Fact]
    public void Minutes_AppendsTheUnit() => Assert.Equal("37 Min", German.Minutes(37));

    [Fact]
    public void Dates_AreWrittenInGerman()
    {
        var friday = new DateOnly(2026, 12, 11);

        Assert.Equal("Freitag, 11. Dezember", German.LongDate(friday));
        Assert.Equal("Heute", German.RelativeDay(friday, friday));
        Assert.Equal("Morgen", German.RelativeDay(friday.AddDays(1), friday));
        Assert.Equal("Sonntag", German.RelativeDay(friday.AddDays(2), friday));
        Assert.Equal("07:05", German.Time(new TimeOnly(7, 5)));
    }

    [Theory]
    [InlineData(1, "1 Schritt")]
    [InlineData(4, "4 Schritte")]
    public void Steps_UsesSingularAndPlural(int count, string expected) => Assert.Equal(expected, German.Steps(count));
}
