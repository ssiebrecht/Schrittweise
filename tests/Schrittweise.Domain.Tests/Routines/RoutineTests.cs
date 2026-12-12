using ErrorOr;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Routines;

namespace Schrittweise.Domain.Tests.Routines;

public sealed class RoutineTests
{
    private static readonly DateOnly Friday = new(2026, 12, 11);
    private static readonly DateOnly Saturday = new(2026, 12, 12);
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeOnly Seven = new(7, 0);

    private static readonly DayOfWeek[] Weekdays =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    private static List<StepDraft> DefaultSteps() =>
    [
        new(null, "Aufstehen", 5),
        new(null, "Duschen", 15),
    ];

    private static ErrorOr<Routine> Create(
        string name = "Morgenroutine",
        IEnumerable<DayOfWeek>? days = null,
        IReadOnlyList<StepDraft>? steps = null) =>
        Routine.Create(name, Seven, days ?? Weekdays, remindAtTime: true, FocusMode.StepByStep, steps ?? DefaultSteps());

    private static Routine ValidRoutine(IReadOnlyList<StepDraft>? steps = null) => ErrorAssert.Success(Create(steps: steps));

    // ---------- Create / validation ----------

    [Fact]
    public void Create_WithValidInput_TrimsNameAndDropsSeconds()
    {
        var routine = ErrorAssert.Success(Routine.Create(
            "  Morgenroutine  ", new TimeOnly(7, 0, 31), Weekdays, remindAtTime: true, FocusMode.StepByStep, DefaultSteps()));

        Assert.Equal("Morgenroutine", routine.Name);
        Assert.Equal(Seven, routine.Schedule.Time);
        Assert.Equal(new[] { "Aufstehen", "Duschen" }, routine.Steps.Select(s => s.Title));
        Assert.Equal(20, routine.TotalMinutes);
        Assert.True(routine.RemindAtTime);
        Assert.False(routine.IsDeleted);
        Assert.Empty(routine.Days);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_ReturnsNameRequired(string name) =>
        ErrorAssert.HasError(Create(name: name), "Routine.Name.Required");

    [Fact]
    public void Create_WithNameLongerThan60Characters_ReturnsNameTooLong()
    {
        ErrorAssert.Success(Create(name: new string('a', 60)));
        ErrorAssert.HasError(Create(name: new string('a', 61)), "Routine.Name.TooLong");
    }

    [Fact]
    public void Create_WithoutWeekdays_ReturnsDaysEmpty() =>
        ErrorAssert.HasError(Create(days: []), "Routine.Days.Empty");

    [Fact]
    public void Create_WithOnlyUndefinedWeekdays_ReturnsDaysEmpty() =>
        ErrorAssert.HasError(Create(days: [(DayOfWeek)9]), "Routine.Days.Empty");

    [Fact]
    public void Create_WithoutTime_ReturnsTimeRequired() =>
        ErrorAssert.HasError(
            Routine.Create("Morgenroutine", null, Weekdays, remindAtTime: true, FocusMode.StepByStep, DefaultSteps()),
            "Routine.Time.Required");

    [Fact]
    public void Create_WithoutSteps_ReturnsStepsEmpty() =>
        ErrorAssert.HasError(Create(steps: []), "Routine.Steps.Empty");

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyStepTitle_ReturnsTitleRequired(string title) =>
        ErrorAssert.HasError(Create(steps: [new StepDraft(null, title, 5)]), "Routine.Steps.TitleRequired");

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(241)]
    public void Create_WithStepMinutesOutOfRange_ReturnsDurationError(int? minutes) =>
        ErrorAssert.HasError(Create(steps: [new StepDraft(null, "Aufstehen", minutes)]), "Routine.Steps.Duration");

    [Theory]
    [InlineData(1)]
    [InlineData(240)]
    public void Create_WithStepMinutesAtTheLimits_Succeeds(int minutes) =>
        ErrorAssert.Success(Create(steps: [new StepDraft(null, "Aufstehen", minutes)]));

    [Fact]
    public void Create_WithSeveralProblems_ReportsAllOfThem()
    {
        var result = Routine.Create(" ", null, [], remindAtTime: false, FocusMode.StepByStep, []);

        string[] expected = ["Routine.Name.Required", "Routine.Time.Required", "Routine.Days.Empty", "Routine.Steps.Empty"];
        Assert.True(result.IsError);
        Assert.Equal(expected, result.Errors.Select(e => e.Code));
    }

    // ---------- Schedule ----------

    [Theory]
    [InlineData(2026, 12, 11, true)] // Friday
    [InlineData(2026, 12, 12, false)] // Saturday
    [InlineData(2026, 12, 13, false)] // Sunday
    [InlineData(2026, 12, 14, true)] // Monday
    public void IsScheduledOn_FollowsTheWeekdays(int year, int month, int day, bool expected) =>
        Assert.Equal(expected, ValidRoutine().IsScheduledOn(new DateOnly(year, month, day)));

    [Fact]
    public void NextScheduledDate_SkipsDaysWithoutSchedule() =>
        Assert.Equal(new DateOnly(2026, 12, 14), ValidRoutine().NextScheduledDate(Friday));

    [Fact]
    public void NextScheduledDate_ForWeeklyRoutine_IsOneWeekLater()
    {
        var routine = ErrorAssert.Success(Create(days: [DayOfWeek.Friday]));

        Assert.Equal(Friday.AddDays(7), routine.NextScheduledDate(Friday));
    }

    // ---------- Steps per day ----------

    [Fact]
    public void ToggleStep_MarksDoneAndThenOpenAgain()
    {
        var routine = ValidRoutine();
        var step = routine.Steps[0].Id;

        Assert.Equal(StepState.Done, ErrorAssert.Success(routine.ToggleStep(Friday, step)));
        Assert.Equal(StepState.Done, routine.GetStepState(Friday, step));

        Assert.Equal(StepState.Open, ErrorAssert.Success(routine.ToggleStep(Friday, step)));
        Assert.Equal(StepState.Open, routine.GetStepState(Friday, step));
        Assert.Empty(routine.Days);
    }

    [Fact]
    public void ToggleStep_OnlyChangesTheGivenDay()
    {
        var routine = ValidRoutine();

        routine.ToggleStep(Friday, routine.Steps[0].Id);

        Assert.Equal(new StepProgress(2, 1, 0), routine.GetProgress(Friday));
        Assert.Equal(new StepProgress(2, 0, 0), routine.GetProgress(Friday.AddDays(3)));
    }

    [Fact]
    public void ToggleStep_OnSkippedStep_MarksItDone()
    {
        var routine = ValidRoutine();
        var step = routine.Steps[0].Id;
        routine.SkipStep(Friday, step);

        Assert.Equal(StepState.Done, ErrorAssert.Success(routine.ToggleStep(Friday, step)));
    }

    [Fact]
    public void ToggleStep_WithUnknownStep_ReturnsStepNotFound() =>
        ErrorAssert.HasError(ValidRoutine().ToggleStep(Friday, StepId.New()), "Routine.Steps.NotFound");

    [Fact]
    public void GetProgress_CountsDoneAndSkippedSteps()
    {
        var routine = ValidRoutine();
        routine.MarkStepDone(Friday, routine.Steps[0].Id);

        Assert.False(routine.GetProgress(Friday).IsComplete);

        routine.SkipStep(Friday, routine.Steps[1].Id);
        var progress = routine.GetProgress(Friday);

        Assert.Equal(new StepProgress(2, 1, 1), progress);
        Assert.True(progress.IsComplete);
        Assert.Null(routine.FirstOpenStep(Friday));
    }

    [Fact]
    public void NextOpenStepAfter_WrapsAroundToTheStart()
    {
        var routine = ValidRoutine(
        [
            new StepDraft(null, "Eins", 5),
            new StepDraft(null, "Zwei", 5),
            new StepDraft(null, "Drei", 5),
        ]);
        routine.MarkStepDone(Friday, routine.Steps[0].Id);

        Assert.Equal("Zwei", routine.FirstOpenStep(Friday)?.Title);
        Assert.Equal("Zwei", routine.NextOpenStepAfter(Friday, routine.Steps[2].Id)?.Title);
    }

    // ---------- Skip day ----------

    [Fact]
    public void SkipDay_AndUndo_RestoresTheDay()
    {
        var routine = ValidRoutine();

        ErrorAssert.Success(routine.SkipDay(Friday));
        Assert.True(routine.IsSkippedOn(Friday));
        Assert.False(routine.IsSkippedOn(Friday.AddDays(3)));

        ErrorAssert.Success(routine.UndoSkipDay(Friday));
        Assert.False(routine.IsSkippedOn(Friday));
        Assert.Empty(routine.Days);
    }

    [Fact]
    public void UndoSkipDay_KeepsStepProgress()
    {
        var routine = ValidRoutine();
        routine.MarkStepDone(Friday, routine.Steps[0].Id);
        routine.SkipDay(Friday);

        routine.UndoSkipDay(Friday);

        Assert.Equal(StepState.Done, routine.GetStepState(Friday, routine.Steps[0].Id));
    }

    [Fact]
    public void SkipDay_OnUnscheduledDay_ReturnsNotScheduled() =>
        ErrorAssert.HasError(ValidRoutine().SkipDay(Saturday), "Routine.Days.NotScheduled");

    [Fact]
    public void MarkStepDone_OnSkippedDay_UnskipsTheDay()
    {
        var routine = ValidRoutine();
        routine.SkipDay(Friday);

        routine.MarkStepDone(Friday, routine.Steps[0].Id);

        Assert.False(routine.IsSkippedOn(Friday));
    }

    // ---------- Delete / restore ----------

    [Fact]
    public void Delete_IsSoftAndCanBeRestored()
    {
        var routine = ValidRoutine();

        ErrorAssert.Success(routine.Delete(Now));
        Assert.True(routine.IsDeleted);
        Assert.Equal(Now, routine.DeletedAt);

        routine.Restore();
        Assert.False(routine.IsDeleted);
        Assert.Null(routine.DeletedAt);
        Assert.Equal("Morgenroutine", routine.Name);
        Assert.Equal(2, routine.Steps.Count);
    }

    [Fact]
    public void DeletedRoutine_RejectsChanges()
    {
        var routine = ValidRoutine();
        routine.Delete(Now);

        ErrorAssert.HasError(routine.Delete(Now), "Routine.Deleted");
        ErrorAssert.HasError(routine.ToggleStep(Friday, routine.Steps[0].Id), "Routine.Deleted");
        ErrorAssert.HasError(routine.SkipDay(Friday), "Routine.Deleted");
        ErrorAssert.HasError(
            routine.Update("Neu", Seven, Weekdays, remindAtTime: true, FocusMode.StepByStep, DefaultSteps()),
            "Routine.Deleted");
    }

    // ---------- Update ----------

    [Fact]
    public void Update_KeepsTodaysStateForUnchangedSteps()
    {
        var routine = ValidRoutine();
        var kept = routine.Steps[0];
        var removed = routine.Steps[1];
        routine.MarkStepDone(Friday, kept.Id);
        routine.MarkStepDone(Friday, removed.Id);

        ErrorAssert.Success(routine.Update(
            "Neuer Morgen",
            new TimeOnly(8, 15),
            [DayOfWeek.Friday],
            remindAtTime: false,
            FocusMode.Pomodoro,
            [new StepDraft(kept.Id, "Aufstehen!", 10), new StepDraft(null, "Kaffee", 5)]));

        Assert.Equal("Neuer Morgen", routine.Name);
        Assert.Equal(new TimeOnly(8, 15), routine.Schedule.Time);
        Assert.False(routine.RemindAtTime);
        Assert.Equal(FocusMode.Pomodoro, routine.FocusMode);

        Assert.Equal(2, routine.Steps.Count);
        Assert.Equal(kept.Id, routine.Steps[0].Id);
        Assert.Equal("Aufstehen!", routine.Steps[0].Title);
        Assert.Equal(10, routine.Steps[0].DurationMinutes);
        Assert.Null(routine.FindStep(removed.Id));

        Assert.Equal(StepState.Done, routine.GetStepState(Friday, kept.Id));
        Assert.Equal(StepState.Open, routine.GetStepState(Friday, routine.Steps[1].Id));
        Assert.Equal(new StepProgress(2, 1, 0), routine.GetProgress(Friday));
        Assert.DoesNotContain(removed.Id, Assert.Single(routine.Days).StepStates.Keys);
    }

    [Fact]
    public void Update_WithInvalidInput_LeavesRoutineUnchanged()
    {
        var routine = ValidRoutine();

        var result = routine.Update("", Seven, [], remindAtTime: false, FocusMode.Pomodoro, []);

        Assert.True(result.IsError);
        Assert.Equal("Morgenroutine", routine.Name);
        Assert.Equal(FocusMode.StepByStep, routine.FocusMode);
        Assert.Equal(2, routine.Steps.Count);
    }

    [Fact]
    public void PruneDaysBefore_ForgetsOlderDaysOnly()
    {
        var routine = ValidRoutine();
        routine.MarkStepDone(Friday, routine.Steps[0].Id);
        routine.MarkStepDone(Friday.AddDays(3), routine.Steps[0].Id);

        routine.PruneDaysBefore(Friday.AddDays(1));

        Assert.Equal(Friday.AddDays(3), Assert.Single(routine.Days).Date);
    }
}
