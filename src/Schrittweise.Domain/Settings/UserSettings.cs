using ErrorOr;
using Schrittweise.Domain.Common;

namespace Schrittweise.Domain.Settings;

public enum FontSize
{
    /// <summary>Follows the browser's font size.</summary>
    System,
    Large,
    ExtraLarge,
}

/// <summary>The user's preferences. There is exactly one instance per browser.</summary>
public sealed class UserSettings : AggregateRoot<Guid>
{
    public static readonly Guid SingletonId = new("5c1f0b52-7b1e-4f2e-9c55-2f1c1b0d7a10");

    private UserSettings(
        FontSize fontSize,
        bool remindersEnabled,
        PomodoroSettings pomodoro,
        bool onboardingCompleted,
        bool notificationPromptShown)
        : base(SingletonId)
    {
        FontSize = fontSize;
        RemindersEnabled = remindersEnabled;
        Pomodoro = pomodoro;
        OnboardingCompleted = onboardingCompleted;
        NotificationPromptShown = notificationPromptShown;
    }

    public FontSize FontSize { get; private set; }

    /// <summary>The user's choice inside the app. The browser permission is separate.</summary>
    public bool RemindersEnabled { get; private set; }

    public PomodoroSettings Pomodoro { get; private set; }

    public bool OnboardingCompleted { get; private set; }

    /// <summary>The "Sollen wir dich erinnern?" screen has been shown once.</summary>
    public bool NotificationPromptShown { get; private set; }

    public static UserSettings CreateDefault() =>
        new(FontSize.System, remindersEnabled: false, PomodoroSettings.Default, onboardingCompleted: false, notificationPromptShown: false);

    internal static UserSettings Rehydrate(
        FontSize fontSize,
        bool remindersEnabled,
        PomodoroSettings pomodoro,
        bool onboardingCompleted,
        bool notificationPromptShown) =>
        new(fontSize, remindersEnabled, pomodoro, onboardingCompleted, notificationPromptShown);

    public void ChangeFontSize(FontSize fontSize) =>
        FontSize = Enum.IsDefined(fontSize) ? fontSize : FontSize.System;

    public void SetRemindersEnabled(bool enabled) => RemindersEnabled = enabled;

    public ErrorOr<Updated> ChangePomodoro(int focusMinutes, int shortBreakMinutes, int longBreakMinutes, int longBreakAfter) =>
        PomodoroSettings.Create(focusMinutes, shortBreakMinutes, longBreakMinutes, longBreakAfter)
            .Then(p =>
            {
                Pomodoro = p;
                return Result.Updated;
            });

    public void CompleteOnboarding() => OnboardingCompleted = true;

    public void MarkNotificationPromptShown() => NotificationPromptShown = true;
}
