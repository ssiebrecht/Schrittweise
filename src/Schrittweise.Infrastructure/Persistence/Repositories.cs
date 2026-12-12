using System.Text.Json.Serialization.Metadata;
using Schrittweise.Application.Common;
using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;
using Schrittweise.Domain.Settings;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Infrastructure.Persistence;

/// <summary>
/// One list in localStorage, read once and kept in memory. Callers get fresh domain
/// objects on every read, so a change that is not saved never leaks into the cache.
/// </summary>
internal sealed class StoredCollection<TStored, TKey>(
    BrowserStorage storage,
    string key,
    JsonTypeInfo<StoredList<TStored>> typeInfo,
    Func<TStored, TKey> keyOf)
    where TStored : class
    where TKey : notnull
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private List<TStored>? _items;

    public void Invalidate() => _items = null;

    public async Task<IReadOnlyList<TStored>> GetAllAsync()
    {
        await _lock.WaitAsync();
        try
        {
            return (await LoadAsync()).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<TStored?> FindAsync(TKey id)
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(i => EqualityComparer<TKey>.Default.Equals(keyOf(i), id));
    }

    public async Task UpsertAsync(TStored item)
    {
        await _lock.WaitAsync();
        try
        {
            var items = await LoadAsync();
            var index = items.FindIndex(i => EqualityComparer<TKey>.Default.Equals(keyOf(i), keyOf(item)));
            if (index >= 0)
            {
                items[index] = item;
            }
            else
            {
                items.Add(item);
            }

            await WriteAsync(items);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task RemoveAsync(TKey id)
    {
        await _lock.WaitAsync();
        try
        {
            var items = await LoadAsync();
            if (items.RemoveAll(i => EqualityComparer<TKey>.Default.Equals(keyOf(i), id)) > 0)
            {
                await WriteAsync(items);
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<List<TStored>> LoadAsync()
    {
        if (_items is null)
        {
            var stored = await storage.ReadAsync(key, typeInfo);
            _items = stored?.Items ?? [];
        }

        return _items;
    }

    private Task WriteAsync(List<TStored> items) =>
        storage.WriteAsync(key, new StoredList<TStored> { Items = items }, typeInfo);
}

internal sealed class RoutineRepository : IRoutineRepository
{
    private readonly StoredCollection<StoredRoutine, Guid> _collection;

    public RoutineRepository(BrowserStorage storage)
    {
        _collection = new(storage, "routines", StorageJsonContext.Default.StoredListStoredRoutine, r => r.Id);
        storage.ExternallyChanged += _collection.Invalidate;
    }

    public async Task<IReadOnlyList<Routine>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await _collection.GetAllAsync()).Select(r => r.ToDomain()).ToList();

    public async Task<Routine?> GetByIdAsync(RoutineId id, CancellationToken cancellationToken = default) =>
        (await _collection.FindAsync(id.Value))?.ToDomain();

    public Task AddAsync(Routine routine, CancellationToken cancellationToken = default) =>
        _collection.UpsertAsync(routine.ToStored());

    public Task UpdateAsync(Routine routine, CancellationToken cancellationToken = default) =>
        _collection.UpsertAsync(routine.ToStored());

    public Task RemoveAsync(RoutineId id, CancellationToken cancellationToken = default) =>
        _collection.RemoveAsync(id.Value);
}

internal sealed class TodoRepository : ITodoRepository
{
    private readonly StoredCollection<StoredTodo, Guid> _collection;

    public TodoRepository(BrowserStorage storage)
    {
        _collection = new(storage, "todos", StorageJsonContext.Default.StoredListStoredTodo, t => t.Id);
        storage.ExternallyChanged += _collection.Invalidate;
    }

    public async Task<IReadOnlyList<Todo>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await _collection.GetAllAsync()).Select(t => t.ToDomain()).ToList();

    public async Task<Todo?> GetByIdAsync(TodoId id, CancellationToken cancellationToken = default) =>
        (await _collection.FindAsync(id.Value))?.ToDomain();

    public Task AddAsync(Todo todo, CancellationToken cancellationToken = default) =>
        _collection.UpsertAsync(todo.ToStored());

    public Task UpdateAsync(Todo todo, CancellationToken cancellationToken = default) =>
        _collection.UpsertAsync(todo.ToStored());

    public Task RemoveAsync(TodoId id, CancellationToken cancellationToken = default) =>
        _collection.RemoveAsync(id.Value);
}

internal sealed class FocusSessionRepository : IFocusSessionRepository
{
    private readonly StoredCollection<StoredFocusSession, FocusTarget> _collection;

    public FocusSessionRepository(BrowserStorage storage)
    {
        _collection = new(
            storage,
            "focus",
            StorageJsonContext.Default.StoredListStoredFocusSession,
            s => new FocusTarget(s.Kind, s.TargetId));
        storage.ExternallyChanged += _collection.Invalidate;
    }

    public async Task<IReadOnlyList<FocusSession>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await _collection.GetAllAsync()).Select(s => s.ToDomain()).ToList();

    public async Task<FocusSession?> GetAsync(FocusTarget target, CancellationToken cancellationToken = default) =>
        (await _collection.FindAsync(target))?.ToDomain();

    public Task SaveAsync(FocusSession session, CancellationToken cancellationToken = default) =>
        _collection.UpsertAsync(session.ToStored());

    public Task RemoveAsync(FocusTarget target, CancellationToken cancellationToken = default) =>
        _collection.RemoveAsync(target);
}

internal sealed class SettingsRepository : ISettingsRepository
{
    private const string Key = "settings";

    private readonly BrowserStorage _storage;
    private StoredSettings? _cached;

    public SettingsRepository(BrowserStorage storage)
    {
        _storage = storage;
        storage.ExternallyChanged += () => _cached = null;
    }

    public async Task<UserSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        _cached ??= await _storage.ReadAsync(Key, StorageJsonContext.Default.StoredSettings)
                    ?? UserSettings.CreateDefault().ToStored();
        return _cached.ToDomain();
    }

    public async Task SaveAsync(UserSettings settings, CancellationToken cancellationToken = default)
    {
        _cached = settings.ToStored();
        await _storage.WriteAsync(Key, _cached, StorageJsonContext.Default.StoredSettings);
    }
}
