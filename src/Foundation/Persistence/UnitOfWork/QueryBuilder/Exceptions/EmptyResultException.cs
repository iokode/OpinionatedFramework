using System;

namespace IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;

/// <summary>
/// The exception that is thrown when a lookup of entities that has to return at least one returns none.
/// </summary>
public class EmptyResultException : EntitySetException
{
    /// <param name="entityType">The type of the entities that were looked up.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entityType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="entityType"/> is not a type of <see cref="Entity"/>.</exception>
    public EmptyResultException(Type entityType) : base(BuildMessage(entityType))
    {
        EntityType = entityType;
    }

    /// <param name="entityType">The type of the entities that were looked up.</param>
    /// <param name="inner">The exception that caused this one.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entityType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="entityType"/> is not a type of <see cref="Entity"/>.</exception>
    public EmptyResultException(Type entityType, Exception inner) : base(BuildMessage(entityType), inner)
    {
        EntityType = entityType;
    }

    /// <summary>
    /// The type of the entities that were looked up.
    /// </summary>
    public Type EntityType { get; }

    private static string BuildMessage(Type entityType)
    {
        EntityTypes.ThrowIfNotEntity(entityType);
        return $"The lookup of '{entityType}' returned no entity when at least one was expected.";
    }
}
