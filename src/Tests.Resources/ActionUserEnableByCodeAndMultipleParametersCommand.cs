using System.Threading;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Resources.Attributes;

namespace IOKode.OpinionatedFramework.Tests.Resources;

[ActionOnResource("user", key: "code", action: "enable")]
public class ActionUserEnableByCodeAndMultipleParametersCommand : Command<string>
{
    public required string Code { get; init; }
    public required string EnableName { get; init; }
    public required bool Enable { get; init; }

    public override async Task ValidateAsync(ValidationErrors errors, CancellationToken cancellationToken)
    {
        await ValidateNestedInputsAsync(errors, cancellationToken);
        if (Enable && string.IsNullOrWhiteSpace(EnableName))
        {
            errors.AddForObject("A name is required to enable a user.");
        }
    }

    protected override Task<string> ExecuteAsync(ICommandExecutionContext executionContext)
    {
        return Task.FromResult($"enabled-by-code-{Code}-{EnableName}-{Enable}");
    }
}
