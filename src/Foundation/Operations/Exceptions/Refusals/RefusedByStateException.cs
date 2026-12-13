using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;

/// <summary>
/// The refusal of an operation because the current state does not allow it. Whoever asked can change the state or give
/// up; repeating the call changes nothing.
/// </summary>
/// <remarks>
/// It is abstract: each refusal is a subclass that takes its own data, builds its message from it and declares its
/// <see cref="OperationRefusedException.Code"/> when it needs one.
/// </remarks>
public abstract class RefusedByStateException : OperationRefusedException
{
    /// <inheritdoc cref="OperationRefusedException(string)"/>
    protected RefusedByStateException(string message) : base(message)
    {
    }

    /// <inheritdoc cref="OperationRefusedException(string, Exception)"/>
    protected RefusedByStateException(string message, Exception inner) : base(message, inner)
    {
    }
}
