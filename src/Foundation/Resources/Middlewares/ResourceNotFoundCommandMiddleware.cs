using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;
using IOKode.OpinionatedFramework.Resources.Exceptions;

namespace IOKode.OpinionatedFramework.Resources.Middlewares;

public class ResourceNotFoundCommandMiddleware : CommandMiddleware
{
    public override async Task ExecuteAsync(ICommandExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync)
    {
        try
        {
            await nextAsync();
        }
        catch (EntityNotFoundException)
        {
            throw new ResourceNotFoundException();
        }
        catch (EmptyResultException)
        {
            throw new ResourceNotFoundException();
        }
        catch (EmptyQueryResultException)
        {
            throw new ResourceNotFoundException();
        }
    }
}