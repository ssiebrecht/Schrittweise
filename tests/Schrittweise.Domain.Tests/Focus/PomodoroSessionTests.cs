using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Settings;

namespace Schrittweise.Domain.Tests.Focus;

/// <summary>Pomodoro with the default settings: 25 min focus, 5 min short break, 15 min long break after 4 focus phases.</summary>
public sealed class PomodoroSessionTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);
    private static readonly DateTimeOffset Start = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly FocusTarget Target = FocusTarget.For(TodoId.New());
    private static readonly PomodoroSettings Pomodoro = PomodoroSettings.Default;

    /// <summary>Length of a full round: 4 × 25 + 3 × 5 + 15 minutes.</summary>
    private const int RoundMinutes = 130;

    private static DateTimeOffset At(double minutes) => Start.AddMinutes(minutes);

    private static FocusSession StartSession(PomodoroSettings? settings = null) =>
        FocusSession.StartPomodoro(Target, Today, settings ?? Pomodoro, Start);

    private static void AssertPhase(FocusSession session, PomodoroPhase phase, int completedFocusPhases, double startedAtMinute)
    {
        Assert.Equal(phase, session.Phase);
        Assert.Equal(completedFocusPhases, session.CompletedFocusPhases);
        Assert.Equal(At(startedAtMinute), session.Timer.RunningSince);
    }

    [Fact]
    public void StartPomodoro_BeginsWithTheFirstFocusPhase()
    {
        var session = StartSession();

        Assert.Equal(FocusMode.Pomodoro, session.Mode);
        Assert.Null(session.CurrentStepId);
        Assert.False(session.IsBreak);
        Assert.Equal(TimeSpan.FromMinutes(25), session.Timer.Duration);
        Assert.Equal(1, session.CurrentFocusPhaseNumber(Pomodoro));
        AssertPhase(session, PomodoroPhase.Focus, 0, 0);
    }

    [Fact]
    public void AdvancePomodoro_BeforeThePhaseEnds_ChangesNothing()
    {
        var session = StartSession();

        Assert.False(session.AdvancePomodoro(At(24.9), Pomodoro));
        AssertPhase(session, PomodoroPhase.Focus, 0, 0);
    }

    [Fact]
    public void AdvancePomodoro_WhenFocusEnds_StartsShortBreakAtThePhaseEnd()
    {
        var session = StartSession();

        Assert.True(session.AdvancePomodoro(At(26), Pomodoro));

        AssertPhase(session, PomodoroPhase.ShortBreak, 1, 25);
        Assert.True(session.IsBreak);
        Assert.Equal(TimeSpan.FromMinutes(4), session.Timer.Remaining(At(26)));
        Assert.Equal(2, session.CurrentFocusPhaseNumber(Pomodoro));
    }

    [Fact]
    public void AdvancePomodoro_FollowsFocusAndShortBreaks_ThenLongBreak_ThenStartsANewRound()
    {
        (int Minute, PomodoroPhase Phase, int Completed)[] expected =
        [
            (25, PomodoroPhase.ShortBreak, 1),
            (30, PomodoroPhase.Focus, 1),
            (55, PomodoroPhase.ShortBreak, 2),
            (60, PomodoroPhase.Focus, 2),
            (85, PomodoroPhase.ShortBreak, 3),
            (90, PomodoroPhase.Focus, 3),
            (115, PomodoroPhase.LongBreak, 4),
            (130, PomodoroPhase.Focus, 0),
            (155, PomodoroPhase.ShortBreak, 1),
        ];

        var session = StartSession();
        foreach (var (minute, phase, completed) in expected)
        {
            Assert.True(session.AdvancePomodoro(At(minute), Pomodoro), $"Expected a phase change at minute {minute}.");
            AssertPhase(session, phase, completed, minute);
            Assert.False(session.AdvancePomodoro(At(minute), Pomodoro));
        }
    }

    [Fact]
    public void CurrentFocusPhaseNumber_CountsWithinTheRound()
    {
        var session = StartSession();

        session.AdvancePomodoro(At(90), Pomodoro);
        Assert.Equal(4, session.CurrentFocusPhaseNumber(Pomodoro));

        session.AdvancePomodoro(At(115), Pomodoro);
        Assert.Equal(1, session.CurrentFocusPhaseNumber(Pomodoro));
    }

    [Fact]
    public void AdvancePomodoro_AfterALongAbsence_CatchesUpEveryMissedPhase()
    {
        var session = StartSession();

        Assert.True(session.AdvancePomodoro(At(120), Pomodoro));
        AssertPhase(session, PomodoroPhase.LongBreak, 4, 115);
        Assert.Equal(TimeSpan.FromMinutes(10), session.Timer.Remaining(At(120)));

        Assert.True(session.AdvancePomodoro(At(140), Pomodoro));
        AssertPhase(session, PomodoroPhase.Focus, 0, 130);
        Assert.Equal(TimeSpan.FromMinutes(15), session.Timer.Remaining(At(140)));
    }

    [Fact]
    public void AdvancePomodoro_AfterSeveralRounds_LandsInTheRightPhase()
    {
        var session = StartSession();

        Assert.True(session.AdvancePomodoro(At((2 * RoundMinutes) + 26), Pomodoro));

        AssertPhase(session, PomodoroPhase.ShortBreak, 1, (2 * RoundMinutes) + 25);
    }

    [Fact]
    public void AdvancePomodoro_UsesLongBreakAfterFromTheSettings()
    {
        var settings = ErrorAssert.Success(PomodoroSettings.Create(25, 5, 15, 2));
        var session = StartSession(settings);

        session.AdvancePomodoro(At(56), settings);
        AssertPhase(session, PomodoroPhase.LongBreak, 2, 55);

        session.AdvancePomodoro(At(71), settings);
        AssertPhase(session, PomodoroPhase.Focus, 0, 70);
    }

    [Fact]
    public void AdvancePomodoro_WhilePaused_DoesNotMoveOn()
    {
        var session = StartSession();
        session.Pause(At(10));

        Assert.False(session.AdvancePomodoro(At(100), Pomodoro));
        Assert.Equal(PomodoroPhase.Focus, session.Phase);
        Assert.Equal(TimeSpan.FromMinutes(15), session.Timer.Remaining(At(100)));

        session.Resume(At(100));
        Assert.False(session.AdvancePomodoro(At(114), Pomodoro));
        Assert.True(session.AdvancePomodoro(At(115), Pomodoro));
        AssertPhase(session, PomodoroPhase.ShortBreak, 1, 115);
    }

    [Fact]
    public void AdvancePomodoro_WhenFinished_DoesNothing()
    {
        var session = StartSession();
        session.Finish(At(5));

        Assert.False(session.AdvancePomodoro(At(100), Pomodoro));
        Assert.Equal(PomodoroPhase.Focus, session.Phase);
    }

    [Fact]
    public void SkipBreak_DuringShortBreak_StartsTheNextFocusPhaseNow()
    {
        var session = StartSession();
        session.AdvancePomodoro(At(26), Pomodoro);

        ErrorAssert.Success(session.SkipBreak(At(27), Pomodoro));

        AssertPhase(session, PomodoroPhase.Focus, 1, 27);
        Assert.Equal(TimeSpan.FromMinutes(25), session.Timer.Duration);
    }

    [Fact]
    public void SkipBreak_DuringLongBreak_StartsANewRound()
    {
        var session = StartSession();
        session.AdvancePomodoro(At(116), Pomodoro);

        ErrorAssert.Success(session.SkipBreak(At(117), Pomodoro));

        AssertPhase(session, PomodoroPhase.Focus, 0, 117);
        Assert.Equal(1, session.CurrentFocusPhaseNumber(Pomodoro));
    }

    [Fact]
    public void SkipBreak_DuringFocus_ReturnsNotInBreak() =>
        ErrorAssert.HasError(StartSession().SkipBreak(At(1), Pomodoro), "Focus.Phase");

    [Fact]
    public void StepByStepOperations_OnPomodoroSession_AreRejected()
    {
        var session = StartSession();

        ErrorAssert.HasError(session.ExtendCurrentStep(), "Focus.Mode");
        ErrorAssert.HasError(session.MoveToStep(StepId.New(), TimeSpan.FromMinutes(5), At(1)), "Focus.Mode");
    }
}
