using ErrorOr;

namespace Schrittweise.Domain.Settings;

/// <summary>Durations of the Pomodoro timer. Values are picked from fixed lists.</summary>
public sealed record PomodoroSettings
{
    public static readonly IReadOnlyList<int> FocusOptions = [15, 20, 25, 30, 45, 50, 60];
    public static readonly IReadOnlyList<int> ShortBreakOptions = [3, 5, 10, 15];
    public static readonly IReadOnlyList<int> LongBreakOptions = [10, 15, 20, 25, 30];
    public static readonly IReadOnlyList<int> LongBreakAfterOptions = [2, 3, 4, 5, 6];

    public static readonly PomodoroSettings Default = new(25, 5, 15, 4);

    private PomodoroSettings(int focusMinutes, int shortBreakMinutes, int longBreakMinutes, int longBreakAfter)
    {
        FocusMinutes = focusMinutes;
        ShortBreakMinutes = shortBreakMinutes;
        LongBreakMinutes = longBreakMinutes;
        LongBreakAfter = longBreakAfter;
    }

    public int FocusMinutes { get; }

    public int ShortBreakMinutes { get; }

    public int LongBreakMinutes { get; }

    /// <summary>Number of focus phases before a long break.</summary>
    public int LongBreakAfter { get; }

    public TimeSpan Focus => TimeSpan.FromMinutes(FocusMinutes);

    public TimeSpan ShortBreak => TimeSpan.FromMinutes(ShortBreakMinutes);

    public TimeSpan LongBreak => TimeSpan.FromMinutes(LongBreakMinutes);

    public static ErrorOr<PomodoroSettings> Create(int focusMinutes, int shortBreakMinutes, int longBreakMinutes, int longBreakAfter)
    {
        var errors = new List<Error>();
        if (!FocusOptions.Contains(focusMinutes))
        {
            errors.Add(SettingsErrors.InvalidOption("Focus"));
        }

        if (!ShortBreakOptions.Contains(shortBreakMinutes))
        {
            errors.Add(SettingsErrors.InvalidOption("ShortBreak"));
        }

        if (!LongBreakOptions.Contains(longBreakMinutes))
        {
            errors.Add(SettingsErrors.InvalidOption("LongBreak"));
        }

        if (!LongBreakAfterOptions.Contains(longBreakAfter))
        {
            errors.Add(SettingsErrors.InvalidOption("LongBreakAfter"));
        }

        return errors.Count > 0
            ? errors
            : new PomodoroSettings(focusMinutes, shortBreakMinutes, longBreakMinutes, longBreakAfter);
    }

    /// <summary>Rebuilds settings from storage; falls back to defaults for unknown values.</summary>
    internal static PomodoroSettings Rehydrate(int focusMinutes, int shortBreakMinutes, int longBreakMinutes, int longBreakAfter) =>
        new(
            FocusOptions.Contains(focusMinutes) ? focusMinutes : Default.FocusMinutes,
            ShortBreakOptions.Contains(shortBreakMinutes) ? shortBreakMinutes : Default.ShortBreakMinutes,
            LongBreakOptions.Contains(longBreakMinutes) ? longBreakMinutes : Default.LongBreakMinutes,
            LongBreakAfterOptions.Contains(longBreakAfter) ? longBreakAfter : Default.LongBreakAfter);
}
