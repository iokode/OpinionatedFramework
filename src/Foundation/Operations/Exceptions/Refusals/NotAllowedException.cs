using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;

/// <summary>
/// The refusal of an operation because whoever asked may not do it. Whoever asked can ask as someone who may, or give
/// up.
/// </summary>
/// <remarks>
/// <para>
/// Nothing in the framework throws it: it is the category for whatever guards permissions in the application, usually
/// a middleware of the pipeline of the operation.
/// </para>
/// <para>
/// It is abstract: each refusal is a subclass that takes its own data, builds its message from it and declares its
/// <see cref="OperationRefusedException.Code"/> when it needs one.
/// </para>
/// </remarks>
public abstract class NotAllowedException : OperationRefusedException
{
    /// <inheritdoc cref="OperationRefusedException(string)"/>
    protected NotAllowedException(string message) : base(message)
    {
    }

    /// <inheritdoc cref="OperationRefusedException(string, Exception)"/>
    protected NotAllowedException(string message, Exception inner) : base(message, inner)
    {
    }
}
