using Schrittweise.Domain.Settings;

namespace Schrittweise.Domain.Tests.Settings;

public sealed class UserSettingsTests
{
    [Fact]
    public void CreateDefault_StartsWithCalmDefaults()
    {
        var settings = UserSettings.CreateDefault();

        Assert.Equal(UserSettings.SingletonId, settings.Id);
        Assert.Equal(FontSize.System, settings.FontSize);
        Assert.False(settings.RemindersEnabled);
        Assert.Equal(PomodoroSettings.Default, settings.Pomodoro);
        Assert.False(settings.OnboardingCompleted);
        Assert.False(settings.NotificationPromptShown);
    }

    [Fact]
    public void ChangePomodoro_WithValidValues_ReplacesTheSettings()
    {
        var settings = UserSettings.CreateDefault();

        ErrorAssert.Success(settings.ChangePomodoro(45, 10, 20, 3));

        Assert.Equal(45, settings.Pomodoro.FocusMinutes);
        Assert.Equal(10, settings.Pomodoro.ShortBreakMinutes);
        Assert.Equal(20, settings.Pomodoro.LongBreakMinutes);
        Assert.Equal(3, settings.Pomodoro.LongBreakAfter);
    }

    [Fact]
    public void ChangePomodoro_WithInvalidValue_KeepsThePreviousSettings()
    {
        var settings = UserSettings.CreateDefault();

        ErrorAssert.HasError(settings.ChangePomodoro(45, 10, 20, 9), "Settings.LongBreakAfter.Invalid");

        Assert.Equal(PomodoroSettings.Default, settings.Pomodoro);
    }

    [Fact]
    public void ChangeFontSize_WithUndefinedValue_FallsBackToSystem()
    {
        var settings = UserSettings.CreateDefault();

        settings.ChangeFontSize(FontSize.ExtraLarge);
        Assert.Equal(FontSize.ExtraLarge, settings.FontSize);

        settings.ChangeFontSize((FontSize)42);
        Assert.Equal(FontSize.System, settings.FontSize);
    }
}
