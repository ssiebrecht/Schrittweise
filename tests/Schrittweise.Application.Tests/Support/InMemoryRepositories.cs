using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;
using Schrittweise.Domain.Settings;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Application.Tests.Support;

/// <summary>
/// Copies aggregates on every read and write, like the real browser storage does:
/// a change that a handler forgets to save is lost, just as it would be in the app.
/// </summary>
internal static class Snapshot
{
    public static Routine Copy(Routine r) => Routine.Rehydrate(
        r.Id,
        r.Name,
        r.Schedule,
        r.RemindAtTime,
        r.FocusMode,
        r.Steps.Select(s => new RoutineStep(s.Id, s.Title, s.DurationMinutes)),
        r.Days.Select(d => new RoutineDay(d.Date, d.IsSkipped, d.StepStates.ToDictionary())),
        r.DeletedAt);

    public static Todo Copy(Todo t) => Todo.Rehydrate(
        t.Id,
        t.Name,
        t.FocusMode,
        t.Steps.Select(s => new TodoStep(s.Id, s.Title, s.DurationMinutes, s.State)),
        t.CreatedAt,
        t.CompletedAt,
        t.DeletedAt);

    public static FocusSession Copy(FocusSession s) => FocusSession.Rehydrate(
        s.Target, s.Mode, s.Date, s.CurrentStepId, s.Timer, s.Phase, s.CompletedFocusPhases, s.IsFinished);

    public static UserSettings Copy(UserSettings s) => UserSettings.Rehydrate(
        s.FontSize, s.RemindersEnabled, s.Pomodoro, s.OnboardingCompleted, s.NotificationPromptShown);
}

/// <summary>An ordered list of stored copies, keyed by id.</summary>
internal sealed class InMemoryStore<TItem, TKey>(Func<TItem, TKey> keyOf, Func<TItem, TItem> copy)
    where TKey : notnull
{
    private readonly List<TItem> _items = [];

    public int Count => _items.Count;

    public IReadOnlyList<TItem> All() => _items.Select(copy).ToList();

    public TItem? Find(TKey id)
    {
        var index = IndexOf(id);
        return index >= 0 ? copy(_items[index]) : default;
    }

    public void Upsert(TItem item)
    {
        var index = IndexOf(keyOf(item));
        if (index >= 0)
        {
            _items[index] = copy(item);
        }
        else
        {
            _items.Add(copy(item));
        }
    }

    public void Remove(TKey id) => _items.RemoveAll(i => EqualityComparer<TKey>.Default.Equals(keyOf(i), id));

    private int IndexOf(TKey id) => _items.FindIndex(i => EqualityComparer<TKey>.Default.Equals(keyOf(i), id));
}

internal sealed class InMemoryRoutineRepository : IRoutineRepository
{
    private readonly InMemoryStore<Routine, RoutineId> _store = new(r => r.Id, Snapshot.Copy);

    public int Count => _store.Count;

    public Task<IReadOnlyList<Routine>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.All());

    public Task<Routine?> GetByIdAsync(RoutineId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Find(id));

    public Task AddAsync(Routine routine, CancellationToken cancellationToken = default)
    {
        _store.Upsert(routine);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Routine routine, CancellationToken cancellationToken = default)
    {
        _store.Upsert(routine);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(RoutineId id, CancellationToken cancellationToken = default)
    {
        _store.Remove(id);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryTodoRepository : ITodoRepository
{
    private readonly InMemoryStore<Todo, TodoId> _store = new(t => t.Id, Snapshot.Copy);

    public int Count => _store.Count;

    public Task<IReadOnlyList<Todo>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.All());

    public Task<Todo?> GetByIdAsync(TodoId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Find(id));

    public Task AddAsync(Todo todo, CancellationToken cancellationToken = default)
    {
        _store.Upsert(todo);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Todo todo, CancellationToken cancellationToken = default)
    {
        _store.Upsert(todo);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(TodoId id, CancellationToken cancellationToken = default)
    {
        _store.Remove(id);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryFocusSessionRepository : IFocusSessionRepository
{
    private readonly InMemoryStore<FocusSession, FocusTarget> _store = new(s => s.Target, Snapshot.Copy);

    public int Count => _store.Count;

    public Task<IReadOnlyList<FocusSession>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.All());

    public Task<FocusSession?> GetAsync(FocusTarget target, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.Find(target));

    public Task SaveAsync(FocusSession session, CancellationToken cancellationToken = default)
    {
        _store.Upsert(session);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(FocusTarget target, CancellationToken cancellationToken = default)
    {
        _store.Remove(target);
        return Task.CompletedTask;
    }
}

internal sealed class InMemorySettingsRepository : ISettingsRepository
{
    private UserSettings _settings = UserSettings.CreateDefault();

    public Task<UserSettings> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Snapshot.Copy(_settings));

    public Task SaveAsync(UserSettings settings, CancellationToken cancellationToken = default)
    {
        _settings = Snapshot.Copy(settings);
        return Task.CompletedTask;
    }
}
