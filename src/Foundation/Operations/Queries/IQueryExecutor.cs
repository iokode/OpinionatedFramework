using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Exceptions;

namespace IOKode.OpinionatedFramework.Operations.Queries;

/// <summary>
/// Represents an interface for executing queries against a database and retrieving results.
/// Provides methods for both single and multiple result query execution with support for optional parameters and transactions.
/// </summary>
public interface IQueryExecutor
{
    /// <summary>
    /// Executes an asynchronous query and retrieves a collection of results of type TResult.
    /// </summary>
    /// <typeparam name="TResult">The type of the result objects to retrieve. It only accepts DTO objects with writable properties.</typeparam>
    /// <param name="query">The SQL query to execute.</param>
    /// <param name="parameters">The parameters to pass to the query. Can be null if no parameters are required.</param>
    /// <param name="dbTransaction">The transaction within which the query should be executed. Can be null.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a collection of TResult objects.
    /// </returns>
    public Task<IReadOnlyCollection<TResult>> QueryAsync<TResult>(string query, object? parameters, IDbTransaction? dbTransaction = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes multiple SQL result sets in a single database call and returns one typed collection per result set.
    /// </summary>
    /// <param name="queryType">
    /// The type of the query object the result sets belong to, or <see langword="null"/> when they are run from SQL
    /// text.
    /// </param>
    /// <param name="resultSets">The result sets to execute.</param>
    /// <param name="directives">The global directives of the query.</param>
    /// <param name="parameters">The parameters to pass to the queries. Can be null if no parameters are required.</param>
    /// <param name="dbTransaction">The transaction within which the queries should be executed. Can be null.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>
    /// A task representing the asynchronous operation. Each item in the result is a typed <see cref="IReadOnlyCollection{T}"/>.
    /// </returns>
    public Task<IReadOnlyList<object>> QueryResultSetsAsync(Type? queryType, IReadOnlyList<QueryResultSet> resultSets, IReadOnlyList<string> directives, object? parameters, IDbTransaction? dbTransaction = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an asynchronous query and retrieves a single result of type TResult.
    /// </summary>
    /// <typeparam name="TResult">The type of the result object to retrieve. It only accepts DTO objects with writable properties.</typeparam>
    /// <param name="query">The SQL query to execute.</param>
    /// <param name="parameters">Optional parameters to include in the query. Can be null.</param>
    /// <param name="dbTransaction">The transaction within which the query should be executed. Can be null.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the single TResult object retrieved from the query.
    /// </returns>
    /// <exception cref="EmptyQueryResultException">The query returns no result.</exception>
    /// <exception cref="NonUniqueQueryResultException">The query returns more than one result.</exception>
    public Task<TResult> QuerySingleAsync<TResult>(string query, object? parameters, IDbTransaction? dbTransaction = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an asynchronous query and retrieves a single result of type TResult, or the default value for TResult if no result is found.
    /// </summary>
    /// <typeparam name="TResult">The type of the result object to retrieve. It only accepts DTO objects with writable properties.</typeparam>
    /// <param name="query">The SQL query to execute.</param>
    /// <param name="parameters">An object containing parameter values to be passed to the query. Can be null.</param>
    /// <param name="dbTransaction">The transaction within which the query should be executed. Can be null.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the single instance of TResult if one is found, otherwise the default value for TResult.
    /// </returns>
    /// <exception cref="NonUniqueQueryResultException">The query returns more than one result.</exception>
    public Task<TResult?> QuerySingleOrDefaultAsync<TResult>(string query, object? parameters, IDbTransaction? dbTransaction = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an asynchronous query and retrieves a collection of results of type TResult.
    /// </summary>
    /// <typeparam name="TResult">The type of the result objects to retrieve. It only accepts DTO object with writable properties.</typeparam>
    /// <param name="query">The SQL query to execute.</param>
    /// <param name="dbTransaction">The transaction within which the query should be executed. Can be null.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains an enumerable collection of TResult objects.
    /// </returns>
    public Task<IReadOnlyCollection<TResult>> QueryAsync<TResult>(string query, IDbTransaction? dbTransaction = null, CancellationToken cancellationToken = default)
    {
        return QueryAsync<TResult>(query, null, dbTransaction, cancellationToken);
    }

    /// <summary>
    /// Executes an asynchronous query and retrieves a single result of type TResult.
    /// </summary>
    /// <typeparam name="TResult">The type of the result object to retrieve. It must be a DTO object with writable properties.</typeparam>
    /// <param name="query">The SQL query to execute.</param>
    /// <param name="dbTransaction">The transaction within which the query should be executed. Can be null.</param>
    /// <param name="cancellationToken">A token to cancel the query execution.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a single TResult object.
    /// </returns>
    /// <exception cref="EmptyQueryResultException">The query returns no result.</exception>
    /// <exception cref="NonUniqueQueryResultException">The query returns more than one result.</exception>
    public Task<TResult> QuerySingleAsync<TResult>(string query, IDbTransaction? dbTransaction = null, CancellationToken cancellationToken = default)
    {
        return QuerySingleAsync<TResult>(query, null, dbTransaction, cancellationToken);
    }

    /// <summary>
    /// Executes an asynchronous query and retrieves a single result of type TResult, or the default value for TResult if no result is found.
    /// </summary>
    /// <typeparam name="TResult">The type of the result object to retrieve. It only accepts DTO object with writable properties.</typeparam>
    /// <param name="query">The SQL query to execute.</param>
    /// <param name="dbTransaction">The transaction within which the query should be executed. Can be null.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the single TResult object retrieved from the query, or the default value for TResult if no result is found.
    /// </returns>
    public Task<TResult?> QuerySingleOrDefaultAsync<TResult>(string query, IDbTransaction? dbTransaction = null, CancellationToken cancellationToken = default)
    {
        return QuerySingleOrDefaultAsync<TResult>(query, null, dbTransaction, cancellationToken);
    }
}
