using ErrorOr;
using Schrittweise.Domain.Settings;

namespace Schrittweise.Domain.Tests.Settings;

public sealed class PomodoroSettingsTests
{
    [Fact]
    public void Default_Is25Focus5ShortBreak15LongBreakAfter4Phases()
    {
        var settings = PomodoroSettings.Default;

        Assert.Equal(25, settings.FocusMinutes);
        Assert.Equal(5, settings.ShortBreakMinutes);
        Assert.Equal(15, settings.LongBreakMinutes);
        Assert.Equal(4, settings.LongBreakAfter);
        Assert.Equal(TimeSpan.FromMinutes(25), settings.Focus);
    }

    [Fact]
    public void Create_WithOfferedValues_Succeeds()
    {
        var settings = ErrorAssert.Success(PomodoroSettings.Create(50, 10, 30, 6));

        Assert.Equal(TimeSpan.FromMinutes(50), settings.Focus);
        Assert.Equal(TimeSpan.FromMinutes(10), settings.ShortBreak);
        Assert.Equal(TimeSpan.FromMinutes(30), settings.LongBreak);
        Assert.Equal(6, settings.LongBreakAfter);
    }

    [Theory]
    [InlineData(24, 5, 15, 4, "Settings.Focus.Invalid")]
    [InlineData(0, 5, 15, 4, "Settings.Focus.Invalid")]
    [InlineData(25, 4, 15, 4, "Settings.ShortBreak.Invalid")]
    [InlineData(25, -5, 15, 4, "Settings.ShortBreak.Invalid")]
    [InlineData(25, 5, 11, 4, "Settings.LongBreak.Invalid")]
    [InlineData(25, 5, 15, 1, "Settings.LongBreakAfter.Invalid")]
    [InlineData(25, 5, 15, 7, "Settings.LongBreakAfter.Invalid")]
    public void Create_WithValueThatIsNotOffered_IsRejected(int focus, int shortBreak, int longBreak, int longBreakAfter, string code)
    {
        var result = PomodoroSettings.Create(focus, shortBreak, longBreak, longBreakAfter);

        Assert.Equal(code, Assert.Single(ErrorsOf(result)).Code);
    }

    [Fact]
    public void Create_WithEveryValueInvalid_ReportsAllFourFields() =>
        Assert.Equal(4, ErrorsOf(PomodoroSettings.Create(1, 1, 1, 1)).Count);

    [Fact]
    public void Rehydrate_FallsBackToDefaultsForUnknownValues()
    {
        var settings = PomodoroSettings.Rehydrate(99, 10, 99, 99);

        Assert.Equal(25, settings.FocusMinutes);
        Assert.Equal(10, settings.ShortBreakMinutes);
        Assert.Equal(15, settings.LongBreakMinutes);
        Assert.Equal(4, settings.LongBreakAfter);
    }

    private static List<Error> ErrorsOf(ErrorOr<PomodoroSettings> result)
    {
        Assert.True(result.IsError);
        return result.Errors.ToList();
    }
}
