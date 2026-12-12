using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;

/// <summary>
/// The refusal of an operation because what was named does not exist. Whoever asked can name something else.
/// </summary>
public class ResourceNotFoundException : OperationRefusedException
{
    /// <param name="soughtType">The type of what was sought.</param>
    /// <exception cref="ArgumentNullException"><paramref name="soughtType"/> is <see langword="null"/>.</exception>
    public ResourceNotFoundException(Type soughtType) : base(BuildMessage(soughtType))
    {
        SoughtType = soughtType;
    }

    /// <param name="soughtType">The type of what was sought.</param>
    /// <param name="inner">The exception that caused the refusal.</param>
    /// <exception cref="ArgumentNullException"><paramref name="soughtType"/> is <see langword="null"/>.</exception>
    public ResourceNotFoundException(Type soughtType, Exception inner) : base(BuildMessage(soughtType), inner)
    {
        SoughtType = soughtType;
    }

    /// <param name="soughtType">The type of what was sought.</param>
    /// <param name="soughtKey">The key it was sought by.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="soughtType"/> or <paramref name="soughtKey"/> is <see langword="null"/>.
    /// </exception>
    public ResourceNotFoundException(Type soughtType, object soughtKey) : base(BuildMessage(soughtType, soughtKey))
    {
        SoughtType = soughtType;
        SoughtKey = soughtKey;
    }

    /// <param name="soughtType">The type of what was sought.</param>
    /// <param name="soughtKey">The key it was sought by.</param>
    /// <param name="inner">The exception that caused the refusal.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="soughtType"/> or <paramref name="soughtKey"/> is <see langword="null"/>.
    /// </exception>
    public ResourceNotFoundException(Type soughtType, object soughtKey, Exception inner)
        : base(BuildMessage(soughtType, soughtKey), inner)
    {
        SoughtType = soughtType;
        SoughtKey = soughtKey;
    }

    /// <summary>
    /// The type of what was sought.
    /// </summary>
    public Type SoughtType { get; }

    /// <summary>
    /// The key it was sought by, or <see langword="null"/> when it was not sought by a key.
    /// </summary>
    public object? SoughtKey { get; }

    private static string BuildMessage(Type soughtType)
    {
        ArgumentNullException.ThrowIfNull(soughtType);
        return $"No '{soughtType.Name}' was found.";
    }

    private static string BuildMessage(Type soughtType, object soughtKey)
    {
        ArgumentNullException.ThrowIfNull(soughtType);
        ArgumentNullException.ThrowIfNull(soughtKey);
        return $"No '{soughtType.Name}' was found with the key '{soughtKey}'.";
    }
}
