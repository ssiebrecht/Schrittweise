using Schrittweise.Domain.Common;
using Schrittweise.Domain.Focus;
using Schrittweise.Domain.Routines;
using Schrittweise.Domain.Settings;
using Schrittweise.Domain.Todos;

namespace Schrittweise.Application.Common;

/// <summary>Stores routines. Returns deleted routines too; callers filter on <see cref="Routine.IsDeleted"/>.</summary>
public interface IRoutineRepository
{
    Task<IReadOnlyList<Routine>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Routine?> GetByIdAsync(RoutineId id, CancellationToken cancellationToken = default);

    Task AddAsync(Routine routine, CancellationToken cancellationToken = default);

    Task UpdateAsync(Routine routine, CancellationToken cancellationToken = default);

    Task RemoveAsync(RoutineId id, CancellationToken cancellationToken = default);
}

/// <summary>Stores TODOs. Returns deleted TODOs too; callers filter on <see cref="Todo.IsDeleted"/>.</summary>
public interface ITodoRepository
{
    Task<IReadOnlyList<Todo>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Todo?> GetByIdAsync(TodoId id, CancellationToken cancellationToken = default);

    Task AddAsync(Todo todo, CancellationToken cancellationToken = default);

    Task UpdateAsync(Todo todo, CancellationToken cancellationToken = default);

    Task RemoveAsync(TodoId id, CancellationToken cancellationToken = default);
}

public interface IFocusSessionRepository
{
    Task<IReadOnlyList<FocusSession>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<FocusSession?> GetAsync(FocusTarget target, CancellationToken cancellationToken = default);

    /// <summary>Adds or replaces the session for its target.</summary>
    Task SaveAsync(FocusSession session, CancellationToken cancellationToken = default);

    Task RemoveAsync(FocusTarget target, CancellationToken cancellationToken = default);
}

public interface ISettingsRepository
{
    /// <summary>Returns the stored settings or defaults.</summary>
    Task<UserSettings> GetAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(UserSettings settings, CancellationToken cancellationToken = default);
}
