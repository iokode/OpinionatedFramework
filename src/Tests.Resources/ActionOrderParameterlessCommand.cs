using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Resources.Attributes;

namespace IOKode.OpinionatedFramework.Tests.Resources;

[ActionOnResource("order", "do action")]
public class ActionOrderParameterlessCommand : Command
{
    protected override Task ExecuteAsync(ICommandExecutionContext executionContext)
    {
        return Task.CompletedTask;
    }
}