using System;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;

namespace IOKode.OpinionatedFramework.Operations.Exceptions;

/// <summary>
/// The exception that is thrown when the refusal of an operation leaves an operation that invoked it, which did not
/// handle it. It is not a refusal of the outer operation but a bug of it, so it is not an
/// <see cref="OperationRefusedException"/>. The refusal is its <see cref="Exception.InnerException"/>.
/// </summary>
public class NestedRefusalException : Exception
{
    /// <param name="operation">
    /// The type of the operation that did not handle the refusal, or <see langword="null"/> for a query run from SQL
    /// text, which has no type.
    /// </param>
    /// <param name="operationKind">The kind of the operation that did not handle the refusal.</param>
    /// <param name="refusal">The refusal of the operation it invoked, with its operation set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="refusal"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The operation of <paramref name="refusal"/> is not set.</exception>
    public NestedRefusalException(Type? operation, OperationKind operationKind, OperationRefusedException refusal)
        : base(BuildMessage(operation, operationKind, refusal), refusal)
    {
        Operation = operation;
        OperationKind = operationKind;
        Refusal = refusal;
    }

    /// <summary>
    /// The type of the operation that did not handle the refusal, or <see langword="null"/> for a query run from SQL
    /// text, which has no type.
    /// </summary>
    public Type? Operation { get; }

    /// <summary>
    /// The kind of the operation that did not handle the refusal.
    /// </summary>
    public OperationKind OperationKind { get; }

    /// <summary>
    /// The refusal of the operation it invoked.
    /// </summary>
    public OperationRefusedException Refusal { get; }

    private static string BuildMessage(Type? operation, OperationKind operationKind, OperationRefusedException refusal)
    {
        ArgumentNullException.ThrowIfNull(refusal);
        if (!refusal.HasOperation)
        {
            throw new ArgumentException(
                $"The operation of the refusal '{refusal.GetType()}' is not set; only a refusal that left the invocation of its operation is nested.",
                nameof(refusal));
        }

        return $"The {Describe(operation, operationKind)} did not handle the refusal of the {Describe(refusal.Operation, refusal.OperationKind)} it invoked: {refusal.Message}";
    }

    private static string Describe(Type? operation, OperationKind operationKind) => operation is null
        ? "query run from SQL text"
        : $"{(operationKind == OperationKind.Command ? "command" : "query")} '{operation}'";
}
