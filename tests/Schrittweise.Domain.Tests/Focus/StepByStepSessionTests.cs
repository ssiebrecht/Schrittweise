using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Settings;

namespace Schrittweise.Domain.Tests.Focus;

public sealed class StepByStepSessionTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);
    private static readonly DateTimeOffset Start = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly FocusTarget Target = FocusTarget.For(RoutineId.New());
    private static readonly StepId FirstStep = StepId.New();
    private static readonly StepId SecondStep = StepId.New();

    private static DateTimeOffset At(double minutes) => Start.AddMinutes(minutes);

    private static FocusSession StartSession(int minutes = 10) =>
        FocusSession.StartStepByStep(Target, Today, FirstStep, TimeSpan.FromMinutes(minutes), Start);

    [Fact]
    public void StartStepByStep_RunsTheTimerForTheFirstStep()
    {
        var session = StartSession();

        Assert.Equal(Target, session.Target);
        Assert.Equal(FocusMode.StepByStep, session.Mode);
        Assert.Equal(Today, session.Date);
        Assert.Equal(FirstStep, session.CurrentStepId);
        Assert.False(session.IsPaused);
        Assert.False(session.IsFinished);
        Assert.False(session.IsBreak);
        Assert.Equal(TimeSpan.FromMinutes(8), session.Timer.Remaining(At(2)));
    }

    [Fact]
    public void RemainingAndOvertime_AreDerivedFromTimestamps_IncludingPauses()
    {
        var session = StartSession();

        session.Pause(At(4));
        Assert.True(session.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(6), session.Timer.Remaining(At(20)));

        session.Resume(At(20));
        Assert.False(session.IsPaused);
        Assert.Equal(TimeSpan.FromMinutes(4), session.Timer.Remaining(At(22)));

        // 4 minutes before the pause + 10 after it = 14 of 10 minutes.
        Assert.Equal(TimeSpan.Zero, session.Timer.Remaining(At(30)));
        Assert.Equal(TimeSpan.FromMinutes(4), session.Timer.Overtime(At(30)));
    }

    [Fact]
    public void ExtendCurrentStep_AddsFiveMinutes()
    {
        var session = StartSession(minutes: 5);
        Assert.Equal(TimeSpan.FromMinutes(2), session.Timer.Overtime(At(7)));

        ErrorAssert.Success(session.ExtendCurrentStep());

        Assert.Equal(TimeSpan.FromMinutes(10), session.Timer.Duration);
        Assert.Equal(TimeSpan.FromMinutes(3), session.Timer.Remaining(At(7)));
        Assert.Equal(TimeSpan.Zero, session.Timer.Overtime(At(7)));
    }

    [Fact]
    public void ExtendCurrentStep_WhenFinished_ReturnsFinished()
    {
        var session = StartSession();
        session.Finish(At(1));

        ErrorAssert.HasError(session.ExtendCurrentStep(), "Focus.Finished");
    }

    [Fact]
    public void MoveToStep_StartsAFreshTimer()
    {
        var session = StartSession();

        ErrorAssert.Success(session.MoveToStep(SecondStep, TimeSpan.FromMinutes(15), At(3)));

        Assert.Equal(SecondStep, session.CurrentStepId);
        Assert.Equal(TimeSpan.FromMinutes(15), session.Timer.Remaining(At(3)));
        Assert.Equal(At(18), session.Timer.EndsAt);
    }

    [Fact]
    public void Finish_StopsTheTimerAndClearsTheStep()
    {
        var session = StartSession();

        session.Finish(At(2));
        session.Resume(At(50));

        Assert.True(session.IsFinished);
        Assert.False(session.IsPaused);
        Assert.Null(session.CurrentStepId);
        Assert.False(session.Timer.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(8), session.Timer.Remaining(At(100)));
    }

    [Fact]
    public void PomodoroOperations_OnStepByStepSession_AreRejected()
    {
        var session = StartSession();

        Assert.False(session.AdvancePomodoro(At(100), PomodoroSettings.Default));
        ErrorAssert.HasError(session.SkipBreak(At(1), PomodoroSettings.Default), "Focus.Mode");
    }
}
