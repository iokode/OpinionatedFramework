using System;

namespace IOKode.OpinionatedFramework.Persistence.UnitOfWork.Exceptions;

/// <summary>
/// The exception that is thrown when an entity changed or stopped existing in the persistent storage after the unit of
/// work read it, so what the unit of work is about to do was decided on data that is no longer true.
/// </summary>
/// <remarks>
/// The unit of work can no longer be used, other than to dispose it. Trying again takes a new one, which reads the
/// entity again.
/// </remarks>
public class ConcurrencyConflictException : UnitOfWorkException
{
    /// <param name="entityName">
    /// The name of the entity, or <see langword="null"/> when the persistent storage does not say which one it is.
    /// </param>
    /// <param name="entityId">
    /// The identifier of the entity, or <see langword="null"/> when the persistent storage does not say which one it is.
    /// </param>
    /// <param name="inner">The exception that caused this one.</param>
    public ConcurrencyConflictException(string? entityName, object? entityId, Exception inner)
        : base(BuildMessage(entityName, entityId), inner)
    {
        EntityName = entityName;
        EntityId = entityId;
    }

    /// <summary>
    /// The name of the entity, or <see langword="null"/> when the persistent storage does not say which one it is.
    /// </summary>
    public string? EntityName { get; }

    /// <summary>
    /// The identifier of the entity, or <see langword="null"/> when the persistent storage does not say which one it is.
    /// </summary>
    public object? EntityId { get; }

    private static string BuildMessage(string? entityName, object? entityId)
    {
        return entityName is null
            ? "An entity changed or was deleted after the unit of work read it."
            : $"The entity '{entityName}' with the ID '{entityId}' changed or was deleted after the unit of work read it.";
    }
}
