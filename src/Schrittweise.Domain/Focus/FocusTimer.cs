namespace Schrittweise.Domain.Focus;

/// <summary>
/// A countdown that can be paused. Time is derived from timestamps only,
/// so it survives reloads and background tabs.
/// </summary>
public sealed record FocusTimer(TimeSpan Duration, TimeSpan ElapsedBeforePause, DateTimeOffset? RunningSince)
{
    public bool IsRunning => RunningSince is not null;

    public static FocusTimer StartNew(TimeSpan duration, DateTimeOffset startedAt) =>
        new(duration, TimeSpan.Zero, startedAt);

    public TimeSpan Elapsed(DateTimeOffset now)
    {
        var running = RunningSince is { } since && now > since ? now - since : TimeSpan.Zero;
        return ElapsedBeforePause + running;
    }

    public TimeSpan Remaining(DateTimeOffset now)
    {
        var remaining = Duration - Elapsed(now);
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public TimeSpan Overtime(DateTimeOffset now)
    {
        var over = Elapsed(now) - Duration;
        return over > TimeSpan.Zero ? over : TimeSpan.Zero;
    }

    public bool IsExpired(DateTimeOffset now) => Elapsed(now) >= Duration;

    /// <summary>The moment the countdown reaches zero, if it is running.</summary>
    public DateTimeOffset? EndsAt => RunningSince is { } since ? since + (Duration - ElapsedBeforePause) : null;

    public FocusTimer Pause(DateTimeOffset now) =>
        IsRunning ? new FocusTimer(Duration, Elapsed(now), null) : this;

    public FocusTimer Resume(DateTimeOffset now) =>
        IsRunning ? this : this with { RunningSince = now };

    public FocusTimer Extend(TimeSpan by) => this with { Duration = Duration + by };
}
