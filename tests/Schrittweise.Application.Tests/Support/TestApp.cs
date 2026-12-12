using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Schrittweise.Application.Common;
using Schrittweise.Application.Routines;
using Schrittweise.Application.Todos;
using Schrittweise.Domain.Common;

namespace Schrittweise.Application.Tests.Support;

/// <summary>
/// The application layer as the app wires it (<see cref="DependencyInjection.AddApplication"/> with real MediatR),
/// backed by in-memory storage and a fake clock whose local time zone is UTC.
/// </summary>
internal sealed class TestApp : IDisposable
{
    /// <summary>Friday, 11 December 2026.</summary>
    public static readonly DateOnly Friday = new(2026, 12, 11);

    public static readonly IReadOnlyList<DayOfWeek> EveryDay =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    /// <summary>"Aufstehen" (5 min) and "Duschen" (15 min).</summary>
    public static readonly IReadOnlyList<StepInput> DefaultSteps = Steps(("Aufstehen", 5), ("Duschen", 15));

    private readonly ServiceProvider _provider;

    private TestApp(DateTimeOffset now)
    {
        Time = new FakeTimeProvider(now);
        Time.SetLocalTimeZone(TimeZoneInfo.Utc);

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(Time);
        services.AddSingleton<IRoutineRepository>(Routines);
        services.AddSingleton<ITodoRepository>(Todos);
        services.AddSingleton<IFocusSessionRepository>(Sessions);
        services.AddSingleton<ISettingsRepository>(Settings);
        services.AddApplication();

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        Mediator = _provider.GetRequiredService<IMediator>();
    }

    public FakeTimeProvider Time { get; }

    public IMediator Mediator { get; }

    public InMemoryRoutineRepository Routines { get; } = new();

    public InMemoryTodoRepository Todos { get; } = new();

    public InMemoryFocusSessionRepository Sessions { get; } = new();

    public InMemorySettingsRepository Settings { get; } = new();

    /// <summary>Starts the clock on Friday, 11 December 2026 at the given time of day.</summary>
    public static TestApp At(int hour, int minute = 0) =>
        new(new DateTimeOffset(Friday.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.Zero));

    public static IReadOnlyList<StepInput> Steps(params (string Title, int? Minutes)[] steps) =>
        steps.Select(s => new StepInput(null, s.Title, s.Minutes)).ToList();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request) => Mediator.Send(request);

    public void AdvanceMinutes(int minutes) => Time.Advance(TimeSpan.FromMinutes(minutes));

    public async Task<Guid> CreateRoutineAsync(
        string name,
        TimeOnly time,
        IReadOnlyList<DayOfWeek>? days = null,
        bool remindAtTime = true,
        FocusMode focusMode = FocusMode.StepByStep,
        IReadOnlyList<StepInput>? steps = null)
    {
        var created = await Send(new CreateRoutineCommand(name, time, days ?? EveryDay, remindAtTime, focusMode, steps ?? DefaultSteps));
        return ErrorAssert.Success(created).Id;
    }

    public async Task<Guid> CreateTodoAsync(string name, FocusMode focusMode = FocusMode.Pomodoro, IReadOnlyList<StepInput>? steps = null)
    {
        var created = await Send(new CreateTodoCommand(name, focusMode, steps ?? Steps(("Sortieren", null), ("Waschen", null))));
        return ErrorAssert.Success(created);
    }

    /// <summary>Ticks off every step of the routine for today.</summary>
    public async Task CompleteRoutineTodayAsync(Guid routineId)
    {
        var detail = ErrorAssert.Success(await Send(new GetRoutineDetailQuery(routineId)));
        foreach (var step in detail.Steps)
        {
            ErrorAssert.Success(await Send(new ToggleRoutineStepCommand(routineId, step.Id)));
        }
    }

    /// <summary>Ticks off every step of the TODO.</summary>
    public async Task CompleteTodoStepsAsync(Guid todoId)
    {
        var detail = ErrorAssert.Success(await Send(new GetTodoDetailQuery(todoId)));
        foreach (var step in detail.Steps)
        {
            ErrorAssert.Success(await Send(new ToggleTodoStepCommand(todoId, step.Id)));
        }
    }

    public void Dispose() => _provider.Dispose();
}
