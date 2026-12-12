using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;

/// <summary>
/// The exception that is thrown when an operation is refused for a reason that belongs to its contract, and not
/// because of a bug. It is what anything downstream matches on to tell a refusal from a bug.
/// </summary>
/// <remarks>
/// <para>
/// Nobody throws it without choosing a category: it is abstract, and only its categories derive from it directly:
/// <see cref="ResourceNotFoundException"/>, <see cref="RefusedByStateException"/>, <see cref="InvalidInputException"/>
/// and <see cref="NotAllowedException"/>.
/// </para>
/// <para>
/// Each refusal builds its message from its own data, and that message is published to whoever asked for the
/// operation, so it says what was refused and why, never details of the code.
/// </para>
/// <para>
/// A refusal is thrown by the operation itself or by a middleware of its pipeline. It is built without its operation:
/// <see cref="OperationBoundary"/> sets it when the refusal leaves the invocation of the operation.
/// </para>
/// </remarks>
public abstract class OperationRefusedException : Exception
{
    private bool hasOperation;
    private Type? operation;
    private OperationKind operationKind;

    /// <param name="message">What was refused and why, as it is published to whoever asked for the operation.</param>
    /// <exception cref="ArgumentException"><paramref name="message"/> is <see langword="null"/>, empty or white space.</exception>
    private protected OperationRefusedException(string message) : base(EnsureMessage(message))
    {
    }

    /// <param name="message">What was refused and why, as it is published to whoever asked for the operation.</param>
    /// <param name="inner">The exception that caused the refusal.</param>
    /// <exception cref="ArgumentException"><paramref name="message"/> is <see langword="null"/>, empty or white space.</exception>
    private protected OperationRefusedException(string message, Exception inner) : base(EnsureMessage(message), inner)
    {
    }

    /// <summary>
    /// The type of the refused operation, or <see langword="null"/> for a query run from SQL text, which has no type.
    /// </summary>
    /// <exception cref="InvalidOperationException">The refusal has not left the invocation of its operation yet.</exception>
    public Type? Operation
    {
        get
        {
            ThrowIfOperationNotSet();
            return this.operation;
        }
    }

    /// <summary>
    /// The kind of the refused operation.
    /// </summary>
    /// <exception cref="InvalidOperationException">The refusal has not left the invocation of its operation yet.</exception>
    public OperationKind OperationKind
    {
        get
        {
            ThrowIfOperationNotSet();
            return this.operationKind;
        }
    }

    /// <summary>
    /// Whether the refused operation is a command.
    /// </summary>
    /// <exception cref="InvalidOperationException">The refusal has not left the invocation of its operation yet.</exception>
    public bool OperationIsCommand => OperationKind == OperationKind.Command;

    /// <summary>
    /// Whether the refused operation is a query.
    /// </summary>
    /// <exception cref="InvalidOperationException">The refusal has not left the invocation of its operation yet.</exception>
    public bool OperationIsQuery => OperationKind == OperationKind.Query;

    /// <summary>
    /// What kind of refusal this is, for whoever has to tell it apart from other refusals of its category, or
    /// <see langword="null"/> when the category says enough.
    /// </summary>
    /// <remarks>
    /// It is declared by the type of the exception, not given where it is thrown: a refusal that needs a code of its
    /// own is a subclass of its category that overrides it. It is lowercase letters and digits, in words joined by
    /// single dashes (<c>order-shipped</c>), and it never changes once given.
    /// </remarks>
    public virtual string? Code => null;

    /// <summary>
    /// Whether the operation of the refusal has been set, that is, whether it has left the invocation of its
    /// operation.
    /// </summary>
    internal bool HasOperation => this.hasOperation;

    /// <summary>
    /// Sets the operation of the refusal when it leaves the invocation of that operation.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="operation"/> is <see langword="null"/> and <paramref name="operationKind"/> is
    /// <see cref="OperationKind.Command"/>: a command always has a type.
    /// </exception>
    /// <exception cref="InvalidOperationException">The operation of the refusal is already set.</exception>
    internal void SetOperation(Type? operation, OperationKind operationKind)
    {
        if (operation is null && operationKind == OperationKind.Command)
        {
            throw new ArgumentNullException(nameof(operation), "A command always has a type.");
        }

        if (this.hasOperation)
        {
            throw new InvalidOperationException(
                $"The operation of the refusal '{GetType()}' is already set to '{this.operation}'.");
        }

        this.operation = operation;
        this.operationKind = operationKind;
        this.hasOperation = true;
    }

    private void ThrowIfOperationNotSet()
    {
        if (!this.hasOperation)
        {
            throw new InvalidOperationException(
                $"The refusal '{GetType()}' has not left the invocation of its operation yet, so its operation is not set.");
        }
    }

    private static string EnsureMessage(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return message;
    }
}
