namespace Schrittweise.Domain.Common;

public abstract class Entity<TId>(TId id) : IEquatable<Entity<TId>>
    where TId : struct
{
    public TId Id { get; } = id;

    public bool Equals(Entity<TId>? other) =>
        other is not null && other.GetType() == GetType() && other.Id.Equals(Id);

    public override bool Equals(object? obj) => obj is Entity<TId> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}

public abstract class AggregateRoot<TId>(TId id) : Entity<TId>(id)
    where TId : struct;
