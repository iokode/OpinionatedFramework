using System;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Operations;

public class OperationBoundaryTests
{
    [Fact]
    public async Task RefusalOfACommand_SetsTheCommandAsItsOperation()
    {
        // Arrange
        var refusal = new OrderShippedException(42);

        // Act
        var exception = await Assert.ThrowsAsync<OrderShippedException>(() =>
            OperationBoundary.InvokeAsync(typeof(ShipOrderCommand), OperationKind.Command, () => throw refusal));

        // Assert
        Assert.Same(refusal, exception);
        Assert.Equal(typeof(ShipOrderCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
        Assert.True(exception.OperationIsCommand);
        Assert.False(exception.OperationIsQuery);
    }

    [Fact]
    public async Task RefusalOfAQuery_SetsTheQueryAsItsOperation()
    {
        // Arrange
        var refusal = new ResourceNotFoundException(typeof(Order), 42);

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            OperationBoundary.InvokeAsync(typeof(GetOrderQuery), OperationKind.Query, () => throw refusal));

        // Assert
        Assert.Equal(typeof(GetOrderQuery), exception.Operation);
        Assert.Equal(OperationKind.Query, exception.OperationKind);
        Assert.False(exception.OperationIsCommand);
        Assert.True(exception.OperationIsQuery);
    }

    [Fact]
    public async Task RefusalOfAQueryRunFromSqlText_IsAQueryWithoutType()
    {
        // Arrange
        var refusal = new ResourceNotFoundException(typeof(Order));

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            OperationBoundary.InvokeAsync(null, OperationKind.Query, () => throw refusal));

        // Assert
        Assert.Null(exception.Operation);
        Assert.Equal(OperationKind.Query, exception.OperationKind);
        Assert.True(exception.OperationIsQuery);
    }

    [Fact]
    public async Task RefusalOfAnOperationWithResult_SetsItsOperation()
    {
        // Arrange
        var refusal = new OrderShippedException(42);

        // Act
        var exception = await Assert.ThrowsAsync<OrderShippedException>(() =>
            OperationBoundary.InvokeAsync<int>(typeof(ShipOrderCommand), OperationKind.Command, () => throw refusal));

        // Assert
        Assert.Equal(typeof(ShipOrderCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
    }

    [Fact]
    public async Task OperationWithResult_ReturnsTheResultOfThePipeline()
    {
        // Act
        var result = await OperationBoundary.InvokeAsync(typeof(GetOrderQuery), OperationKind.Query, () => Task.FromResult(26));

        // Assert
        Assert.Equal(26, result);
    }

    [Fact]
    public async Task RefusalOfAnInvokedOperation_IsANestedRefusal()
    {
        // Arrange
        var refusal = new OrderShippedException(42);

        // Act
        var exception = await Assert.ThrowsAsync<NestedRefusalException>(() =>
            OperationBoundary.InvokeAsync(typeof(CheckoutCommand), OperationKind.Command, () =>
                OperationBoundary.InvokeAsync(typeof(ShipOrderCommand), OperationKind.Command, () => throw refusal)));

        // Assert
        Assert.Equal(typeof(CheckoutCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
        Assert.Same(refusal, exception.Refusal);
        Assert.Same(refusal, exception.InnerException);
        Assert.Equal(typeof(ShipOrderCommand), refusal.Operation);
        Assert.Equal(
            "The command 'IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Operations.OperationBoundaryTests+CheckoutCommand' did not handle the refusal of the command 'IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Operations.OperationBoundaryTests+ShipOrderCommand' it invoked: The order '42' has already been shipped.",
            exception.Message);
    }

    [Fact]
    public async Task RefusalOfAQueryRunFromSqlTextInvokedFromACommand_IsANestedRefusal()
    {
        // Arrange
        var refusal = new ResourceNotFoundException(typeof(Order), 42);

        // Act
        var exception = await Assert.ThrowsAsync<NestedRefusalException>(() =>
            OperationBoundary.InvokeAsync<int>(typeof(CheckoutCommand), OperationKind.Command, () =>
                OperationBoundary.InvokeAsync<int>(null, OperationKind.Query, () => throw refusal)));

        // Assert
        Assert.Same(refusal, exception.Refusal);
        Assert.Equal(
            "The command 'IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Operations.OperationBoundaryTests+CheckoutCommand' did not handle the refusal of the query run from SQL text it invoked: No 'Order' was found with the key '42'.",
            exception.Message);
    }

    [Fact]
    public async Task NestedRefusal_LeavesTheOuterOperationsAsItIs()
    {
        // Arrange
        var refusal = new OrderShippedException(42);
        NestedRefusalException? nested = null;

        // Act
        var exception = await Assert.ThrowsAsync<NestedRefusalException>(async () =>
        {
            try
            {
                await OperationBoundary.InvokeAsync(typeof(GetOrderQuery), OperationKind.Query, () =>
                    OperationBoundary.InvokeAsync(typeof(CheckoutCommand), OperationKind.Command, () =>
                        OperationBoundary.InvokeAsync(typeof(ShipOrderCommand), OperationKind.Command, () => throw refusal)));
            }
            catch (NestedRefusalException caught)
            {
                nested = caught;
                throw;
            }
        });

        // Assert
        Assert.Same(nested, exception);
        Assert.Equal(typeof(CheckoutCommand), exception.Operation);
    }

    [Fact]
    public async Task ExceptionThatIsNotARefusal_GoesOnUntouched()
    {
        // Arrange
        var bug = new InvalidOperationException("Bug.");

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            OperationBoundary.InvokeAsync(typeof(ShipOrderCommand), OperationKind.Command, () => throw bug));

        // Assert
        Assert.Same(bug, exception);
    }

    [Fact]
    public async Task CommandWithoutType_Throws()
    {
        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            OperationBoundary.InvokeAsync(null, OperationKind.Command, () => Task.CompletedTask));

        // Assert
        Assert.Equal("operation", exception.ParamName);
    }

    [Fact]
    public async Task KindThatIsNotAKindOfOperation_Throws()
    {
        // Act
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            OperationBoundary.InvokeAsync(typeof(ShipOrderCommand), (OperationKind) 7, () => Task.CompletedTask));

        // Assert
        Assert.Equal("operationKind", exception.ParamName);
    }

    [Fact]
    public void NestedRefusal_OfARefusalThatHasNotLeftItsOperation_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() =>
            new NestedRefusalException(typeof(CheckoutCommand), OperationKind.Command, new OrderShippedException(42)));

        // Assert
        Assert.Equal("refusal", exception.ParamName);
    }

    private class Order;

    private class ShipOrderCommand;

    private class CheckoutCommand;

    private class GetOrderQuery;

    private class OrderShippedException(int orderId) : RefusedByStateException($"The order '{orderId}' has already been shipped.")
    {
        public override string Code => "order-shipped";
    }
}
