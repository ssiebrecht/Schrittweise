using System.Globalization;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;
using Schrittweise.Domain.Settings;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Infrastructure.Persistence;

/// <summary>Converts between the domain and the stored shape.</summary>
internal static class StoredMapping
{
    private const string TimeFormat = "HH:mm";

    // ---------- Routine ----------

    public static StoredRoutine ToStored(this Routine routine) => new()
    {
        Id = routine.Id.Value,
        Name = routine.Name,
        Time = routine.Schedule.Time.ToString(TimeFormat, CultureInfo.InvariantCulture),
        Days = routine.Schedule.Days.Order().ToList(),
        RemindAtTime = routine.RemindAtTime,
        FocusMode = routine.FocusMode,
        Steps = routine.Steps
            .Select(s => new StoredRoutineStep { Id = s.Id.Value, Title = s.Title, Minutes = s.DurationMinutes })
            .ToList(),
        History = routine.Days
            .OrderBy(d => d.Date)
            .Select(d => new StoredRoutineDay
            {
                Date = d.Date,
                Skipped = d.IsSkipped,
                Steps = d.StepStates.ToDictionary(p => p.Key.Value, p => p.Value),
            })
            .ToList(),
        DeletedAt = routine.DeletedAt,
    };

    public static Routine ToDomain(this StoredRoutine stored)
    {
        var time = TimeOnly.TryParseExact(stored.Time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : new TimeOnly(8, 0);

        var days = stored.Days.Count > 0 ? stored.Days : Enum.GetValues<DayOfWeek>().ToList();
        var schedule = Schedule.Create(time, days).Value;

        return Routine.Rehydrate(
            new RoutineId(stored.Id),
            stored.Name,
            schedule,
            stored.RemindAtTime,
            stored.FocusMode,
            stored.Steps.Select(s => new RoutineStep(new StepId(s.Id), s.Title, s.Minutes)),
            stored.History.Select(d => new RoutineDay(
                d.Date,
                d.Skipped,
                d.Steps.ToDictionary(p => new StepId(p.Key), p => p.Value))),
            stored.DeletedAt);
    }

    // ---------- Todo ----------

    public static StoredTodo ToStored(this Todo todo) => new()
    {
        Id = todo.Id.Value,
        Name = todo.Name,
        FocusMode = todo.FocusMode,
        Steps = todo.Steps
            .Select(s => new StoredTodoStep { Id = s.Id.Value, Title = s.Title, Minutes = s.DurationMinutes, State = s.State })
            .ToList(),
        CreatedAt = todo.CreatedAt,
        CompletedAt = todo.CompletedAt,
        DeletedAt = todo.DeletedAt,
    };

    public static Todo ToDomain(this StoredTodo stored) => Todo.Rehydrate(
        new TodoId(stored.Id),
        stored.Name,
        stored.FocusMode,
        stored.Steps.Select(s => new TodoStep(new StepId(s.Id), s.Title, s.Minutes, s.State)),
        stored.CreatedAt,
        stored.CompletedAt,
        stored.DeletedAt);

    // ---------- Focus ----------

    public static StoredFocusSession ToStored(this FocusSession session) => new()
    {
        Kind = session.Target.Kind,
        TargetId = session.Target.Id,
        Mode = session.Mode,
        Date = session.Date,
        CurrentStepId = session.CurrentStepId?.Value,
        Duration = session.Timer.Duration,
        ElapsedBeforePause = session.Timer.ElapsedBeforePause,
        RunningSince = session.Timer.RunningSince,
        Phase = session.Phase,
        CompletedFocusPhases = session.CompletedFocusPhases,
        IsFinished = session.IsFinished,
    };

    public static FocusSession ToDomain(this StoredFocusSession stored) => FocusSession.Rehydrate(
        new FocusTarget(stored.Kind, stored.TargetId),
        stored.Mode,
        stored.Date,
        stored.CurrentStepId is { } id ? new StepId(id) : null,
        new FocusTimer(stored.Duration, stored.ElapsedBeforePause, stored.RunningSince),
        stored.Phase,
        stored.CompletedFocusPhases,
        stored.IsFinished);

    // ---------- Settings ----------

    public static StoredSettings ToStored(this UserSettings settings) => new()
    {
        FontSize = settings.FontSize,
        RemindersEnabled = settings.RemindersEnabled,
        FocusMinutes = settings.Pomodoro.FocusMinutes,
        ShortBreakMinutes = settings.Pomodoro.ShortBreakMinutes,
        LongBreakMinutes = settings.Pomodoro.LongBreakMinutes,
        LongBreakAfter = settings.Pomodoro.LongBreakAfter,
        OnboardingCompleted = settings.OnboardingCompleted,
        NotificationPromptShown = settings.NotificationPromptShown,
    };

    public static UserSettings ToDomain(this StoredSettings stored) => UserSettings.Rehydrate(
        stored.FontSize,
        stored.RemindersEnabled,
        PomodoroSettings.Rehydrate(stored.FocusMinutes, stored.ShortBreakMinutes, stored.LongBreakMinutes, stored.LongBreakAfter),
        stored.OnboardingCompleted,
        stored.NotificationPromptShown);
}
