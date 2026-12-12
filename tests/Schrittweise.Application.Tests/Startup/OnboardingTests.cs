using Schrittweise.Application.Routines;
using Schrittweise.Application.Startup;
using Schrittweise.Application.Tests.Support;
using Schrittweise.Application.Todos;

namespace Schrittweise.Application.Tests.Startup;

public sealed class OnboardingTests
{
    [Fact]
    public async Task CompleteOnboarding_OnAnEmptyStart_AddsSampleRoutinesAndTodos()
    {
        using var app = TestApp.At(12);

        var view = await app.Send(new CompleteOnboardingCommand(AddSampleData: true));

        Assert.True(view.OnboardingCompleted);

        // 11 December 2026 is a Friday.
        var routines = await app.Send(new GetAllRoutinesQuery());
        Assert.Equal(new[] { "Morgenroutine", "Mittagsroutine", "Abendroutine" }, routines.Today.Select(r => r.Name));
        Assert.Equal(new[] { "Wohnung putzen", "Woche planen" }, routines.OtherDays.Select(r => r.Name));

        var todos = await app.Send(new GetTodosQuery());
        Assert.Equal(new[] { "Wäsche waschen", "Paket zur Post bringen" }, todos.Open.Select(t => t.Name));
        Assert.Equal(2, todos.Open[0].DoneCount);
        Assert.Equal("Müll rausbringen", Assert.Single(todos.Done).Name);
    }

    [Fact]
    public async Task CompleteOnboarding_WithExistingData_AddsNoSamples()
    {
        using var app = TestApp.At(12);
        var id = await app.CreateTodoAsync("Eigenes TODO");

        await app.Send(new CompleteOnboardingCommand(AddSampleData: true));

        Assert.Empty(await app.Routines.GetAllAsync());
        Assert.Equal(id, Assert.Single(await app.Todos.GetAllAsync()).Id.Value);
    }

    [Fact]
    public async Task CompleteOnboarding_WithoutSampleData_LeavesTheAppEmpty()
    {
        using var app = TestApp.At(12);

        var view = await app.Send(new CompleteOnboardingCommand(AddSampleData: false));

        Assert.True(view.OnboardingCompleted);
        Assert.Empty(await app.Routines.GetAllAsync());
        Assert.Empty(await app.Todos.GetAllAsync());
    }

    [Fact]
    public async Task CompleteOnboarding_WhenAlreadyCompleted_AddsNoSamples()
    {
        using var app = TestApp.At(12);
        await app.Send(new CompleteOnboardingCommand(AddSampleData: false));

        await app.Send(new CompleteOnboardingCommand(AddSampleData: true));

        Assert.Empty(await app.Routines.GetAllAsync());
        Assert.Empty(await app.Todos.GetAllAsync());
    }
}
