using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Queries;
using IOKode.OpinionatedFramework.Resources.Exceptions;

namespace IOKode.OpinionatedFramework.Resources.Middlewares;

public class ResourceNotFoundQueryMiddleware : QueryMiddleware
{
    public override async Task ExecuteAsync(IQueryExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync)
    {
        try
        {
            await nextAsync();
        }
        catch (EmptyQueryResultException)
        {
            throw new ResourceNotFoundException();
        }
    }
}