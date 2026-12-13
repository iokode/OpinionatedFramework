using System;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;

namespace IOKode.OpinionatedFramework.Operations;

/// <summary>
/// The boundary of the invocation of an operation, where it is decided whether a refusal belongs to that operation or
/// comes from an operation it invoked. An executor of commands or queries runs the whole pipeline of each invocation
/// (its middlewares and the operation itself) inside it.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>
/// A refusal that leaves the pipeline without an operation was thrown by the operation or by a middleware of its
/// pipeline: the boundary sets the operation on it and lets it go on.
/// </item>
/// <item>
/// A refusal that leaves the pipeline with an operation already set left the boundary of an operation invoked from
/// this one, which did not handle it. It is not a refusal of this operation but a bug of it: the boundary throws a
/// <see cref="NestedRefusalException"/> in its place.
/// </item>
/// <item>Any other exception goes on untouched.</item>
/// </list>
/// </remarks>
public static class OperationBoundary
{
    /// <summary>
    /// Runs the pipeline of the invocation of an operation that returns no result.
    /// </summary>
    /// <param name="operation">
    /// The type of the operation, or <see langword="null"/> for a query run from SQL text, which has no type.
    /// </param>
    /// <param name="operationKind">The kind of the operation.</param>
    /// <param name="pipeline">The whole pipeline of the invocation: its middlewares and the operation itself.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="pipeline"/> is <see langword="null"/>, or <paramref name="operation"/> is
    /// <see langword="null"/> and <paramref name="operationKind"/> is <see cref="OperationKind.Command"/>: a command
    /// always has a type.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="operationKind"/> is not a kind of operation.</exception>
    /// <exception cref="NestedRefusalException">A refusal of an operation invoked from this one left the pipeline.</exception>
    public static async Task InvokeAsync(Type? operation, OperationKind operationKind, Func<Task> pipeline)
    {
        ThrowIfInvalid(operation, operationKind, pipeline);

        try
        {
            await pipeline();
        }
        catch (OperationRefusedException refusal) when (refusal.HasOperation)
        {
            throw new NestedRefusalException(operation, operationKind, refusal);
        }
        catch (OperationRefusedException refusal)
        {
            refusal.SetOperation(operation, operationKind);
            throw;
        }
    }

    /// <summary>
    /// Runs the pipeline of the invocation of an operation that returns a result.
    /// </summary>
    /// <typeparam name="TResult">The type of the result of the operation.</typeparam>
    /// <param name="operation">
    /// The type of the operation, or <see langword="null"/> for a query run from SQL text, which has no type.
    /// </param>
    /// <param name="operationKind">The kind of the operation.</param>
    /// <param name="pipeline">The whole pipeline of the invocation: its middlewares and the operation itself.</param>
    /// <returns>The result of the pipeline.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="pipeline"/> is <see langword="null"/>, or <paramref name="operation"/> is
    /// <see langword="null"/> and <paramref name="operationKind"/> is <see cref="OperationKind.Command"/>: a command
    /// always has a type.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="operationKind"/> is not a kind of operation.</exception>
    /// <exception cref="NestedRefusalException">A refusal of an operation invoked from this one left the pipeline.</exception>
    public static async Task<TResult> InvokeAsync<TResult>(Type? operation, OperationKind operationKind,
        Func<Task<TResult>> pipeline)
    {
        ThrowIfInvalid(operation, operationKind, pipeline);

        try
        {
            return await pipeline();
        }
        catch (OperationRefusedException refusal) when (refusal.HasOperation)
        {
            throw new NestedRefusalException(operation, operationKind, refusal);
        }
        catch (OperationRefusedException refusal)
        {
            refusal.SetOperation(operation, operationKind);
            throw;
        }
    }

    private static void ThrowIfInvalid(Type? operation, OperationKind operationKind, Delegate pipeline)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        if (!Enum.IsDefined(operationKind))
        {
            throw new ArgumentOutOfRangeException(nameof(operationKind), operationKind,
                $"'{operationKind}' is not a kind of operation.");
        }

        if (operation is null && operationKind == OperationKind.Command)
        {
            throw new ArgumentNullException(nameof(operation), "A command always has a type.");
        }
    }
}
