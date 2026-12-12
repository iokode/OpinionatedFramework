using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;

namespace IOKode.OpinionatedFramework.Resources.Middlewares;

/// <summary>
/// Translates every lookup of a command that finds nothing into a <see cref="ResourceNotFoundException"/>, with the
/// exception of the lookup as its inner exception: an <see cref="EntityNotFoundException"/> (with the type of the
/// entity and its identifier), an <see cref="EmptyResultException"/> (with the type of the entity) and an
/// <see cref="EmptyQueryResultException"/> (with the type of the result).
/// </summary>
public class ResourceNotFoundCommandMiddleware : CommandMiddleware
{
    public override async Task ExecuteAsync(ICommandExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync)
    {
        try
        {
            await nextAsync();
        }
        catch (EntityNotFoundException exception)
        {
            throw new ResourceNotFoundException(exception.EntityType, exception.AttemptedId, exception);
        }
        catch (EmptyResultException exception)
        {
            throw new ResourceNotFoundException(exception.EntityType, exception);
        }
        catch (EmptyQueryResultException exception)
        {
            throw new ResourceNotFoundException(exception.ResultType, exception);
        }
    }
}
