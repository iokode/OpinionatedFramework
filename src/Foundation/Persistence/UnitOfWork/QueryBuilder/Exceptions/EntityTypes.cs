using System;

namespace IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;

internal static class EntityTypes
{
    /// <exception cref="ArgumentNullException"><paramref name="entityType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="entityType"/> is not a type of <see cref="Entity"/>.</exception>
    public static void ThrowIfNotEntity(Type entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);
        if (!typeof(Entity).IsAssignableFrom(entityType))
        {
            throw new ArgumentException($"The type '{entityType}' is not a type of '{typeof(Entity)}'.", nameof(entityType));
        }
    }
}
