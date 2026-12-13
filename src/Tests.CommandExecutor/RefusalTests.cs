using System.Threading;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Commands.Extensions;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.CommandExecutor;

public class RefusalTests
{
    [Fact]
    public async Task RefusalOfTheCommand_SaysTheCommand()
    {
        // Arrange
        var executor = Helpers.CreateExecutor(_ => { });

        // Act
        var exception = await Assert.ThrowsAsync<OrderShippedException>(() =>
            executor.InvokeAsync(new ShipOrderCommand(), CancellationToken.None));

        // Assert
        Assert.Equal(typeof(ShipOrderCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
    }

    [Fact]
    public async Task RefusalOfTheCommandWithResult_SaysTheCommand()
    {
        // Arrange
        var executor = Helpers.CreateExecutor(_ => { });

        // Act
        var exception = await Assert.ThrowsAsync<OrderShippedException>(() =>
            executor.InvokeAsync<ShipOrderReturningCommand, int>(new ShipOrderReturningCommand(), CancellationToken.None));

        // Assert
        Assert.Equal(typeof(ShipOrderReturningCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
    }

    [Fact]
    public async Task RefusalOfAMiddlewareOfThePipeline_IsARefusalOfTheCommand()
    {
        // Arrange
        var executor = Helpers.CreateExecutor(options => options.AddMiddleware<ForbiddingMiddleware>());

        // Act
        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            executor.InvokeAsync(new DoNothingCommand(), CancellationToken.None));

        // Assert
        Assert.Equal(typeof(DoNothingCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
    }

    [Fact]
    public async Task InvalidInput_SaysTheCommand()
    {
        // Arrange
        var executor = Helpers.CreateExecutor(_ => { });

        // Act
        var exception = await Assert.ThrowsAsync<InvalidInputException>(() =>
            executor.InvokeAsync(new RenameCommand { Name = "" }, CancellationToken.None));

        // Assert
        Assert.Equal(typeof(RenameCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
    }

    [Fact]
    public async Task RefusalOfAnInvokedCommand_IsANestedRefusal()
    {
        // Arrange
        var executor = Helpers.CreateRegisteredExecutorWithSampleScopedService(_ => { });

        // Act
        var exception = await Assert.ThrowsAsync<NestedRefusalException>(() =>
            executor.InvokeAsync(new CheckoutCommand(), CancellationToken.None));

        // Assert
        Assert.Equal(typeof(CheckoutCommand), exception.Operation);
        var refusal = Assert.IsType<OrderShippedException>(exception.Refusal);
        Assert.Equal(typeof(ShipOrderCommand), refusal.Operation);
    }

    [Fact]
    public async Task RefusalOfAMiddlewareOfAnInvokedCommand_IsANestedRefusal()
    {
        // Arrange
        var executor = Helpers.CreateRegisteredExecutorWithSampleScopedService(options =>
            options.AddMiddleware<ForbiddingMiddlewareForInnerCommands>());

        // Act
        var exception = await Assert.ThrowsAsync<NestedRefusalException>(() =>
            executor.InvokeAsync(new InvokeDoNothingCommand(), CancellationToken.None));

        // Assert
        Assert.Equal(typeof(InvokeDoNothingCommand), exception.Operation);
        var refusal = Assert.IsType<ForbiddenException>(exception.Refusal);
        Assert.Equal(typeof(DoNothingCommand), refusal.Operation);
    }

    [Fact]
    public async Task RefusalOfAnInvokedCommandHandledByTheCommand_IsNotARefusal()
    {
        // Arrange
        var executor = Helpers.CreateRegisteredExecutorWithSampleScopedService(_ => { });

        // Act
        var result = await executor.InvokeAsync<TryCheckoutCommand, bool>(new TryCheckoutCommand(), CancellationToken.None);

        // Assert
        Assert.False(result);
    }

    private class OrderShippedException() : RefusedByStateException("The order has already been shipped.")
    {
        public override string Code => "order-shipped";
    }

    private class ForbiddenException() : NotAllowedException("Whoever asked may not do this.");

    private class ShipOrderCommand : Command
    {
        protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => throw new OrderShippedException();
    }

    private class ShipOrderReturningCommand : Command<int>
    {
        protected override Task<int> ExecuteAsync(ICommandExecutionContext executionContext) => throw new OrderShippedException();
    }

    private class DoNothingCommand : Command
    {
        protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => Task.CompletedTask;
    }

    private class RenameCommand : Command
    {
        public required string Name { get; init; }

        public override Task ValidateAsync(ValidationErrors errors, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(Name))
            {
                errors.Add(nameof(Name), "A name is required.");
            }

            return Task.CompletedTask;
        }

        protected override Task ExecuteAsync(ICommandExecutionContext executionContext) => Task.CompletedTask;
    }

    private class CheckoutCommand : Command
    {
        protected override async Task ExecuteAsync(ICommandExecutionContext executionContext)
        {
            await new ShipOrderCommand().InvokeAsync(executionContext.CancellationToken);
        }
    }

    private class InvokeDoNothingCommand : Command
    {
        protected override async Task ExecuteAsync(ICommandExecutionContext executionContext)
        {
            await new DoNothingCommand().InvokeAsync(executionContext.CancellationToken);
        }
    }

    private class TryCheckoutCommand : Command<bool>
    {
        protected override async Task<bool> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            try
            {
                await new ShipOrderCommand().InvokeAsync(executionContext.CancellationToken);
                return true;
            }
            catch (OrderShippedException)
            {
                return false;
            }
        }
    }

    private class ForbiddingMiddleware : CommandMiddleware
    {
        public override Task ExecuteAsync(ICommandExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync) =>
            throw new ForbiddenException();
    }

    private class ForbiddingMiddlewareForInnerCommands : CommandMiddleware
    {
        public override Task ExecuteAsync(ICommandExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync) =>
            executionContext.CommandType == typeof(DoNothingCommand) ? throw new ForbiddenException() : nextAsync();
    }
}
