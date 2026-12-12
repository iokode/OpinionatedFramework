using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions;

/// <summary>
/// The exception that is thrown when a query that has to return one result returns none.
/// </summary>
public class EmptyQueryResultException : Exception
{
    /// <param name="resultType">The type of the result the query had to return.</param>
    /// <exception cref="ArgumentNullException"><paramref name="resultType"/> is <see langword="null"/>.</exception>
    public EmptyQueryResultException(Type resultType) : base(BuildMessage(resultType))
    {
        ResultType = resultType;
    }

    /// <summary>
    /// The type of the result the query had to return.
    /// </summary>
    public Type ResultType { get; }

    private static string BuildMessage(Type resultType)
    {
        ArgumentNullException.ThrowIfNull(resultType);
        return $"The query returned no result of '{resultType}' when one was expected.";
    }
}
