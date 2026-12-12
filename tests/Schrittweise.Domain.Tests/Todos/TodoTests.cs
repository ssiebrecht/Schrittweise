using Schrittweise.Domain.Common;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Domain.Tests.Todos;

public sealed class TodoTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private static List<StepDraft> Steps(params string[] titles) =>
        titles.Select(t => new StepDraft(null, t, null)).ToList();

    private static Todo CreateTodo() =>
        ErrorAssert.Success(Todo.Create("Wäsche waschen", FocusMode.Pomodoro, Steps("Sortieren", "Waschen"), Now));

    private static void MarkAllDone(Todo todo)
    {
        foreach (var step in todo.Steps)
        {
            ErrorAssert.Success(todo.MarkStepDone(step.Id));
        }
    }

    // ---------- Create / validation ----------

    [Fact]
    public void Create_ForPomodoro_AllowsStepsWithoutMinutes()
    {
        var todo = ErrorAssert.Success(Todo.Create("  Wäsche waschen ", FocusMode.Pomodoro, Steps("Sortieren", "Waschen"), Now));

        Assert.Equal("Wäsche waschen", todo.Name);
        Assert.Equal(Now, todo.CreatedAt);
        Assert.Equal(new StepProgress(2, 0, 0), todo.Progress);
        Assert.All(todo.Steps, s => Assert.Equal(StepState.Open, s.State));
        Assert.Equal(0, todo.TotalMinutes);
        Assert.False(todo.IsCompleted);
        Assert.False(todo.AllStepsDone);
    }

    [Fact]
    public void Create_ForStepByStep_RequiresMinutes() =>
        ErrorAssert.HasError(
            Todo.Create("Wäsche waschen", FocusMode.StepByStep, Steps("Sortieren"), Now),
            "Todo.Steps.Duration");

    [Theory]
    [InlineData(0)]
    [InlineData(241)]
    public void Create_WithMinutesOutOfRange_ReturnsDurationError(int minutes) =>
        ErrorAssert.HasError(
            Todo.Create("Wäsche waschen", FocusMode.Pomodoro, [new StepDraft(null, "Sortieren", minutes)], Now),
            "Todo.Steps.Duration");

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithEmptyName_ReturnsNameRequired(string name) =>
        ErrorAssert.HasError(Todo.Create(name, FocusMode.Pomodoro, Steps("Sortieren"), Now), "Todo.Name.Required");

    [Fact]
    public void Create_WithNameLongerThan60Characters_ReturnsNameTooLong() =>
        ErrorAssert.HasError(Todo.Create(new string('a', 61), FocusMode.Pomodoro, Steps("Sortieren"), Now), "Todo.Name.TooLong");

    [Fact]
    public void Create_WithInvalidSteps_ReturnsErrors()
    {
        ErrorAssert.HasError(Todo.Create("Wäsche", FocusMode.Pomodoro, [], Now), "Todo.Steps.Empty");
        ErrorAssert.HasError(Todo.Create("Wäsche", FocusMode.Pomodoro, Steps(" "), Now), "Todo.Steps.TitleRequired");
        ErrorAssert.HasError(Todo.Create("Wäsche", FocusMode.Pomodoro, Steps(new string('x', 81)), Now), "Todo.Steps.TitleTooLong");
        ErrorAssert.HasError(
            Todo.Create("Wäsche", FocusMode.Pomodoro, Steps([.. Enumerable.Range(1, 31).Select(i => $"Schritt {i}")]), Now),
            "Todo.Steps.TooMany");
    }

    // ---------- Update ----------

    [Fact]
    public void Update_ChangesNameAndKeepsStateOfExistingSteps()
    {
        var todo = CreateTodo();
        var kept = todo.Steps[0];
        todo.MarkStepDone(kept.Id);

        ErrorAssert.Success(todo.Update(
            "Wäsche erledigen",
            FocusMode.StepByStep,
            [new StepDraft(kept.Id, "Sortieren!", 5), new StepDraft(null, "Bügeln", 20)]));

        Assert.Equal("Wäsche erledigen", todo.Name);
        Assert.Equal(FocusMode.StepByStep, todo.FocusMode);
        Assert.Equal(new[] { "Sortieren!", "Bügeln" }, todo.Steps.Select(s => s.Title));
        Assert.Equal(kept.Id, todo.Steps[0].Id);
        Assert.Equal(StepState.Done, todo.Steps[0].State);
        Assert.Equal(StepState.Open, todo.Steps[1].State);
        Assert.Equal(25, todo.TotalMinutes);
    }

    [Fact]
    public void Update_WithInvalidInput_LeavesTodoUnchanged()
    {
        var todo = CreateTodo();

        ErrorAssert.HasError(todo.Update("", FocusMode.Pomodoro, Steps("Neu")), "Todo.Name.Required");

        Assert.Equal("Wäsche waschen", todo.Name);
        Assert.Equal(2, todo.Steps.Count);
    }

    [Fact]
    public void Update_AddingAnOpenStepToCompletedTodo_ReopensIt()
    {
        var todo = CreateTodo();
        MarkAllDone(todo);
        todo.Complete(Now);

        var drafts = todo.Steps.Select(s => new StepDraft(s.Id, s.Title, null)).Append(new StepDraft(null, "Bügeln", null)).ToList();
        ErrorAssert.Success(todo.Update(todo.Name, todo.FocusMode, drafts));

        Assert.False(todo.IsCompleted);
        Assert.Null(todo.CompletedAt);
    }

    // ---------- Steps ----------

    [Fact]
    public void ToggleStep_MarksDoneAndThenOpenAgain()
    {
        var todo = CreateTodo();
        var step = todo.Steps[0].Id;

        Assert.Equal(StepState.Done, ErrorAssert.Success(todo.ToggleStep(step)));
        Assert.Equal(new StepProgress(2, 1, 0), todo.Progress);

        Assert.Equal(StepState.Open, ErrorAssert.Success(todo.ToggleStep(step)));
        Assert.Equal(new StepProgress(2, 0, 0), todo.Progress);
    }

    [Fact]
    public void ToggleStep_WithUnknownStep_ReturnsStepNotFound() =>
        ErrorAssert.HasError(CreateTodo().ToggleStep(StepId.New()), "Todo.Steps.NotFound");

    [Fact]
    public void NextOpenStepAfter_WrapsAroundToTheStart()
    {
        var todo = ErrorAssert.Success(Todo.Create("Paket", FocusMode.Pomodoro, Steps("Packen", "Etikett", "Post"), Now));
        todo.MarkStepDone(todo.Steps[0].Id);

        Assert.Equal("Etikett", todo.FirstOpenStep()?.Title);
        Assert.Equal("Etikett", todo.NextOpenStepAfter(todo.Steps[2].Id)?.Title);
    }

    // ---------- Complete / reopen ----------

    [Fact]
    public void Complete_WithOpenSteps_ReturnsStepsOpen()
    {
        var todo = CreateTodo();
        todo.MarkStepDone(todo.Steps[0].Id);

        ErrorAssert.HasError(todo.Complete(Now), "Todo.Steps.Open");
        Assert.False(todo.IsCompleted);
    }

    [Fact]
    public void Complete_WhenAllStepsDone_SetsCompletedAt()
    {
        var todo = CreateTodo();
        MarkAllDone(todo);

        ErrorAssert.Success(todo.Complete(Now));

        Assert.True(todo.IsCompleted);
        Assert.Equal(Now, todo.CompletedAt);
        ErrorAssert.HasError(todo.Complete(Now), "Todo.Completed");
    }

    [Fact]
    public void Reopen_ClearsCompletionButKeepsSteps()
    {
        var todo = CreateTodo();
        MarkAllDone(todo);
        todo.Complete(Now);

        todo.Reopen();

        Assert.False(todo.IsCompleted);
        Assert.True(todo.AllStepsDone);
    }

    [Fact]
    public void ReopeningAStep_OfCompletedTodo_ClearsCompletion()
    {
        var todo = CreateTodo();
        MarkAllDone(todo);
        todo.Complete(Now);

        ErrorAssert.Success(todo.ToggleStep(todo.Steps[1].Id));

        Assert.False(todo.IsCompleted);
    }

    // ---------- Delete / restore ----------

    [Fact]
    public void Delete_IsSoftAndCanBeRestored()
    {
        var todo = CreateTodo();

        ErrorAssert.Success(todo.Delete(Now));
        Assert.True(todo.IsDeleted);
        Assert.Equal(Now, todo.DeletedAt);

        todo.Restore();
        Assert.False(todo.IsDeleted);
        Assert.Equal(2, todo.Steps.Count);
    }

    [Fact]
    public void DeletedTodo_RejectsChanges()
    {
        var todo = CreateTodo();
        todo.Delete(Now);

        ErrorAssert.HasError(todo.Delete(Now), "Todo.Deleted");
        ErrorAssert.HasError(todo.ToggleStep(todo.Steps[0].Id), "Todo.Deleted");
        ErrorAssert.HasError(todo.Complete(Now), "Todo.Deleted");
        ErrorAssert.HasError(todo.Update("Neu", FocusMode.Pomodoro, Steps("Eins")), "Todo.Deleted");
    }
}
