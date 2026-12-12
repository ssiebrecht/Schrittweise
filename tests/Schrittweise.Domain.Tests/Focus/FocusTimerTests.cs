using Schrittweise.Domain.Focus;

namespace Schrittweise.Domain.Tests.Focus;

public sealed class FocusTimerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset At(double minutes) => Start.AddMinutes(minutes);

    private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);

    [Fact]
    public void RunningTimer_CountsDownFromItsStart()
    {
        var timer = FocusTimer.StartNew(TenMinutes, Start);

        Assert.True(timer.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(4), timer.Elapsed(At(4)));
        Assert.Equal(TimeSpan.FromMinutes(6), timer.Remaining(At(4)));
        Assert.Equal(TimeSpan.Zero, timer.Overtime(At(4)));
        Assert.False(timer.IsExpired(At(4)));
        Assert.Equal(At(10), timer.EndsAt);
    }

    [Fact]
    public void ExpiredTimer_ReportsOvertimeInsteadOfNegativeRemaining()
    {
        var timer = FocusTimer.StartNew(TenMinutes, Start);

        Assert.True(timer.IsExpired(At(10)));
        Assert.Equal(TimeSpan.Zero, timer.Remaining(At(13)));
        Assert.Equal(TimeSpan.FromMinutes(3), timer.Overtime(At(13)));
    }

    [Fact]
    public void TimestampsBeforeTheStart_CountAsNothingElapsed() =>
        Assert.Equal(TenMinutes, FocusTimer.StartNew(TenMinutes, Start).Remaining(At(-1)));

    [Fact]
    public void PausedTimer_StopsCountingUntilResumed()
    {
        var paused = FocusTimer.StartNew(TenMinutes, Start).Pause(At(3));

        Assert.False(paused.IsRunning);
        Assert.Null(paused.EndsAt);
        Assert.Equal(TimeSpan.FromMinutes(7), paused.Remaining(At(30)));

        var resumed = paused.Resume(At(30));

        Assert.Equal(TimeSpan.FromMinutes(5), resumed.Remaining(At(32)));
        Assert.Equal(At(37), resumed.EndsAt);
    }

    [Fact]
    public void PauseAndResume_AreNoOpsInTheMatchingState()
    {
        var running = FocusTimer.StartNew(TenMinutes, Start);
        var paused = running.Pause(At(1));

        Assert.Same(running, running.Resume(At(2)));
        Assert.Same(paused, paused.Pause(At(2)));
    }

    [Fact]
    public void Extend_AddsToTheDuration()
    {
        var timer = FocusTimer.StartNew(TenMinutes, Start).Extend(TimeSpan.FromMinutes(5));

        Assert.Equal(TimeSpan.FromMinutes(15), timer.Duration);
        Assert.Equal(At(15), timer.EndsAt);
    }
}
