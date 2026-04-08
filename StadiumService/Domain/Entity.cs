namespace StadiumService.Domain;

public class Entity<TId>(TId id) : IEquatable<Entity<TId>>
    where TId : notnull
{
    public TId Id { get; } = id;

    public override bool Equals(object? obj) => Equals(obj as Entity<TId>);

    public override int GetHashCode() => Id.GetHashCode();

    public bool Equals(Entity<TId>? other) => other != null && Id.Equals(other.Id);
}
