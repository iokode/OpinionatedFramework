using System;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Commands.Extensions;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;
using IOKode.OpinionatedFramework.Resources.Attributes;
using IOKode.OpinionatedFramework.Tests.Resources;

namespace IOKode.OpinionatedFramework.Tests.ResourceControllers;

/// <summary>
/// Refused because the order has been shipped: a refusal by state with a code of its own.
/// </summary>
[ActionOnResource("order", "ship", "id")]
public class ActionOrderShipCommand : Command
{
    public required int Id { get; init; }

    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => throw new OrderShippedException(Id);
}

/// <summary>
/// Refused because the order is locked: a refusal by state without a code.
/// </summary>
[ActionOnResource("order", "cancel", "id")]
public class ActionOrderCancelCommand : Command
{
    public required int Id { get; init; }

    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => throw new OrderLockedException(Id);
}

/// <summary>
/// Refused because whoever asked may not approve orders: a refusal by permission without a code.
/// </summary>
[ActionOnResource("order", "approve", "id")]
public class ActionOrderApproveCommand : Command
{
    public required int Id { get; init; }

    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => throw new ApprovalForbiddenException();
}

/// <summary>
/// Refused because whoever asked may not audit orders: a refusal by permission with a code of its own.
/// </summary>
[ActionOnResource("order", "audit", "id")]
public class ActionOrderAuditCommand : Command
{
    public required int Id { get; init; }

    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => throw new AuditForbiddenException();
}

/// <summary>
/// Refused because the shipment of the order does not exist: a refusal of a resource not found with a code of its own,
/// thrown by the command itself.
/// </summary>
[ActionOnResource("order", "track", "id")]
public class ActionOrderTrackCommand : Command
{
    public required int Id { get; init; }

    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => throw new ShipmentNotFoundException(Id);
}

/// <summary>
/// Looks up entities that do not exist, without a key: translated into a refusal of a resource not found.
/// </summary>
[ActionOnResource("order", "find empty")]
public class ActionOrderFindEmptyCommand : Command
{
    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) =>
        throw new EmptyResultException(typeof(NotFoundEntity));
}

/// <summary>
/// Runs a query that returns no result: translated into a refusal of a resource not found.
/// </summary>
[ActionOnResource("order", "query empty")]
public class ActionOrderQueryEmptyCommand : Command
{
    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) =>
        throw new EmptyQueryResultException(typeof(ShipmentResult));
}

/// <summary>
/// Invokes a command that is refused, without handling its refusal: a bug of this command.
/// </summary>
[ActionOnResource("order", "invoke shipped", "id")]
public class ActionOrderInvokeShippedCommand : Command
{
    public required int Id { get; init; }

    protected override async Task ExecuteAsync(ICommandExecutionContext executionContext)
    {
        await new ActionOrderShipCommand { Id = Id }.InvokeAsync(executionContext.CancellationToken);
    }
}

/// <summary>
/// Calls a method that is not valid for the state of an object without checking it first: a bug of this command.
/// </summary>
[ActionOnResource("order", "fail")]
public class ActionOrderFailCommand : Command
{
    protected override Task ExecuteAsync(ICommandExecutionContext executionContext) =>
        throw new InvalidOperationException("The order cannot be shipped twice.");
}

public class Shipment;

public record ShipmentResult;

public class OrderShippedException(int orderId) : RefusedByStateException($"The order '{orderId}' has already been shipped.")
{
    public override string Code => "order-shipped";
}

public class OrderLockedException(int orderId) : RefusedByStateException($"The order '{orderId}' is locked.");

public class ApprovalForbiddenException() : NotAllowedException("Whoever asked may not approve orders.");

public class AuditForbiddenException() : NotAllowedException("Whoever asked may not audit orders.")
{
    public override string Code => "audit-forbidden";
}

public class ShipmentNotFoundException(int orderId) : ResourceNotFoundException(typeof(Shipment), orderId)
{
    public override string Code => "shipment-not-found";
}
