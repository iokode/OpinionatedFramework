using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions;

/// <summary>
/// The exception that is thrown when a query that has to return at most one result returns more than one.
/// </summary>
public class NonUniqueQueryResultException : Exception
{
    /// <param name="resultType">The type of the result the query had to return.</param>
    /// <exception cref="ArgumentNullException"><paramref name="resultType"/> is <see langword="null"/>.</exception>
    public NonUniqueQueryResultException(Type resultType) : base(BuildMessage(resultType))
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
        return $"The query returned more than one result of '{resultType}' when at most one was expected.";
    }
}
