using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Operations.Queries;

namespace IOKode.OpinionatedFramework.Resources.Middlewares;

/// <summary>
/// Translates a query that has to return one result and returns none into a <see cref="ResourceNotFoundException"/>
/// with the type of the result, with the <see cref="EmptyQueryResultException"/> as its inner exception.
/// </summary>
public class ResourceNotFoundQueryMiddleware : QueryMiddleware
{
    public override async Task ExecuteAsync(IQueryExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync)
    {
        try
        {
            await nextAsync();
        }
        catch (EmptyQueryResultException exception)
        {
            throw new ResourceNotFoundException(exception.ResultType, exception);
        }
    }
}
