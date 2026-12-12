using System.Text.Json.Serialization;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Settings;

namespace Schrittweise.Infrastructure.Persistence;

// The shape of the data in localStorage. Kept apart from the domain so the
// domain can change without breaking what users already stored.

internal sealed class StoredList<T>
{
    public int Version { get; set; } = StoredFormat.CurrentVersion;

    public List<T> Items { get; set; } = [];
}

internal static class StoredFormat
{
    public const int CurrentVersion = 1;
}

internal sealed class StoredRoutine
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    /// <summary>"HH:mm".</summary>
    public string Time { get; set; } = "08:00";

    public List<DayOfWeek> Days { get; set; } = [];

    public bool RemindAtTime { get; set; }

    public FocusMode FocusMode { get; set; } = FocusMode.StepByStep;

    public List<StoredRoutineStep> Steps { get; set; } = [];

    public List<StoredRoutineDay> History { get; set; } = [];

    public DateTimeOffset? DeletedAt { get; set; }
}

internal sealed class StoredRoutineStep
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";

    public int Minutes { get; set; }
}

internal sealed class StoredRoutineDay
{
    public DateOnly Date { get; set; }

    public bool Skipped { get; set; }

    public Dictionary<Guid, StepState> Steps { get; set; } = [];
}

internal sealed class StoredTodo
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public FocusMode FocusMode { get; set; } = FocusMode.Pomodoro;

    public List<StoredTodoStep> Steps { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
}

internal sealed class StoredTodoStep
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";

    public int? Minutes { get; set; }

    public StepState State { get; set; }
}

internal sealed class StoredFocusSession
{
    public FocusTargetKind Kind { get; set; }

    public Guid TargetId { get; set; }

    public FocusMode Mode { get; set; }

    public DateOnly Date { get; set; }

    public Guid? CurrentStepId { get; set; }

    public TimeSpan Duration { get; set; }

    public TimeSpan ElapsedBeforePause { get; set; }

    public DateTimeOffset? RunningSince { get; set; }

    public PomodoroPhase Phase { get; set; }

    public int CompletedFocusPhases { get; set; }

    public bool IsFinished { get; set; }
}

internal sealed class StoredSettings
{
    public int Version { get; set; } = StoredFormat.CurrentVersion;

    public FontSize FontSize { get; set; }

    public bool RemindersEnabled { get; set; }

    public int FocusMinutes { get; set; }

    public int ShortBreakMinutes { get; set; }

    public int LongBreakMinutes { get; set; }

    public int LongBreakAfter { get; set; }

    public bool OnboardingCompleted { get; set; }

    public bool NotificationPromptShown { get; set; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(StoredList<StoredRoutine>))]
[JsonSerializable(typeof(StoredList<StoredTodo>))]
[JsonSerializable(typeof(StoredList<StoredFocusSession>))]
[JsonSerializable(typeof(StoredSettings))]
internal sealed partial class StorageJsonContext : JsonSerializerContext;
