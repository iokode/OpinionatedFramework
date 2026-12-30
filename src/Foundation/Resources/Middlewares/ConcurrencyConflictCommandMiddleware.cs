using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.Exceptions;

namespace IOKode.OpinionatedFramework.Resources.Middlewares;

/// <summary>
/// Translates every <see cref="ConcurrencyConflictException"/> of a command into a
/// <see cref="ConcurrentChangeException"/>, with the conflict as its inner exception.
/// </summary>
public class ConcurrencyConflictCommandMiddleware : CommandMiddleware
{
    public override async Task ExecuteAsync(ICommandExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync)
    {
        try
        {
            await nextAsync();
        }
        catch (ConcurrencyConflictException exception)
        {
            throw new ConcurrentChangeException(exception);
        }
    }
}
