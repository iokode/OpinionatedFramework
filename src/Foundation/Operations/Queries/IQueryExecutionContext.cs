using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using IOKode.OpinionatedFramework.Utilities;

namespace IOKode.OpinionatedFramework.Operations.Queries;

/// <summary>
/// Represents the context in which a query is executed.
/// </summary>
public interface IQueryExecutionContext
{
    /// <summary>
    /// The type of the query object being executed, or <see langword="null"/> for a query run from SQL text, which has
    /// no type.
    /// </summary>
    public Type? QueryType { get; }

    /// <summary>
    /// The database transaction associated with the query context, if any.
    /// </summary>
    public IDbTransaction? Transaction { get; }

    /// <summary>
    /// Indicates whether the query has already been executed.
    /// </summary>
    public bool IsExecuted { get; }

    /// <summary>
    /// Indicates whether the query has more than one result set.
    /// </summary>
    public bool HasMultipleResultSets { get; }

    /// <summary>
    /// Gets the global directives associated with the query.
    /// </summary>
    /// <remarks>A directive is a comment in the SQL file that starts with "-- @".</remarks>
    public ICollection<string> Directives { get; }

    /// <summary>
    /// Gets the collection of parameters used in the query.
    /// </summary>
    /// <remarks>Use <see cref="SetParameter"/> to give a value to a parameter before the query is executed.</remarks>
    public object? Parameters { get; }

    /// <summary>
    /// Whether the query has a parameter with the given name.
    /// </summary>
    /// <param name="name">The name of the parameter, as declared in the SQL file (<c>some_id</c>) or as its property (<c>SomeId</c>).</param>
    public bool HasParameter(string name) => QueryParameterUtilities.HasParameter(Parameters, name);

    /// <summary>
    /// Sets the value of a parameter before the query is executed.
    /// </summary>
    /// <remarks>
    /// This is the way to give a value to the parameters declared with <c>-- @parameter &lt;type&gt; &lt;name&gt; from middleware</c>,
    /// which are marked with <see cref="SetByMiddlewareAttribute"/> and are not bound from the request by the generated
    /// resource controllers. It can also replace the value of any other parameter.
    /// </remarks>
    /// <param name="name">The name of the parameter, as declared in the SQL file (<c>some_id</c>) or as its property (<c>SomeId</c>).</param>
    /// <param name="value">The value of the parameter.</param>
    /// <exception cref="ArgumentException">The query has no parameter with that name, or the value is not of its type.</exception>
    /// <exception cref="InvalidOperationException">The parameter cannot be written, for example because the parameters object is an anonymous object.</exception>
    public void SetParameter(string name, object? value) => QueryParameterUtilities.SetParameter(Parameters, name, value);

    /// <summary>
    /// The cancellation token associated with the query execution.
    /// </summary>
    /// <remarks>The same instance that the <see cref="IQueryExecutor"/> receives.</remarks>
    public CancellationToken CancellationToken { get; }

    /// <summary>
    /// The original raw SQL text for the query execution, including every result set block when the query has multiple result sets.
    /// </summary>
    /// <remarks>Middlewares must modify the <see cref="IQueryResultSetExecutionContext.RawQuery"/> of the corresponding result set instead.</remarks>
    public string RawQuery { get; }

    /// <summary>
    /// Gets the result sets that compose the query execution.
    /// </summary>
    /// <remarks>Queries with a single result set expose one implicit result set with a null name.</remarks>
    public IReadOnlyList<IQueryResultSetExecutionContext> ResultSets { get; }

    /// <summary>
    /// Retrieves the collection of result set results obtained after executing the query.
    /// </summary>
    /// <exception cref="System.InvalidOperationException">Thrown when the query is not executed yet.</exception>
    public IReadOnlyList<object> Results { get; }

    /// <summary>
    /// Unique identifier of the pipeline.
    /// </summary>
    public Guid TraceID { get; }
}
