using System;

namespace IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;

/// <summary>
/// The exception that is thrown when no entity has the identifier that was looked up.
/// </summary>
public class EntityNotFoundException : EntitySetException
{
    /// <param name="entityType">The type of the entity that was looked up.</param>
    /// <param name="attemptedId">The identifier that was looked up.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/> or <paramref name="attemptedId"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="entityType"/> is not a type of <see cref="Entity"/>.</exception>
    public EntityNotFoundException(Type entityType, object attemptedId) : base(BuildMessage(entityType, attemptedId))
    {
        EntityType = entityType;
        AttemptedId = attemptedId;
    }

    /// <param name="entityType">The type of the entity that was looked up.</param>
    /// <param name="attemptedId">The identifier that was looked up.</param>
    /// <param name="inner">The exception that caused this one.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/> or <paramref name="attemptedId"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="entityType"/> is not a type of <see cref="Entity"/>.</exception>
    public EntityNotFoundException(Type entityType, object attemptedId, Exception inner)
        : base(BuildMessage(entityType, attemptedId), inner)
    {
        EntityType = entityType;
        AttemptedId = attemptedId;
    }

    /// <summary>
    /// The type of the entity that was looked up.
    /// </summary>
    public Type EntityType { get; }

    /// <summary>
    /// The identifier that was looked up.
    /// </summary>
    public object AttemptedId { get; }

    private static string BuildMessage(Type entityType, object attemptedId)
    {
        EntityTypes.ThrowIfNotEntity(entityType);
        ArgumentNullException.ThrowIfNull(attemptedId);
        return $"No entity of '{entityType}' was found with the ID '{attemptedId}'.";
    }
}
