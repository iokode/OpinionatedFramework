using System;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Operations.Exceptions.Refusals;

public class RefusalsTests
{
    [Fact]
    public void ResourceNotFound_WithKey_SaysTheTypeAndTheKey()
    {
        // Act
        var exception = new ResourceNotFoundException(typeof(Order), 42);

        // Assert
        Assert.Equal(typeof(Order), exception.SoughtType);
        Assert.Equal(42, exception.SoughtKey);
        Assert.Equal("No 'Order' was found with the key '42'.", exception.Message);
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void ResourceNotFound_WithoutKey_SaysTheType()
    {
        // Act
        var exception = new ResourceNotFoundException(typeof(Order));

        // Assert
        Assert.Equal(typeof(Order), exception.SoughtType);
        Assert.Null(exception.SoughtKey);
        Assert.Equal("No 'Order' was found.", exception.Message);
    }

    [Fact]
    public void ResourceNotFound_WithInnerException_KeepsIt()
    {
        // Arrange
        var inner = new InvalidOperationException("Inner.");

        // Act
        var withKey = new ResourceNotFoundException(typeof(Order), 42, inner);
        var withoutKey = new ResourceNotFoundException(typeof(Order), inner);

        // Assert
        Assert.Same(inner, withKey.InnerException);
        Assert.Same(inner, withoutKey.InnerException);
    }

    [Fact]
    public void ResourceNotFound_NullType_Throws()
    {
        // Act
        var withKey = Assert.Throws<ArgumentNullException>(() => new ResourceNotFoundException(null!, 42));
        var withoutKey = Assert.Throws<ArgumentNullException>(() => new ResourceNotFoundException((Type) null!));

        // Assert
        Assert.Equal("soughtType", withKey.ParamName);
        Assert.Equal("soughtType", withoutKey.ParamName);
    }

    [Fact]
    public void ResourceNotFound_NullKey_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new ResourceNotFoundException(typeof(Order), (object) null!));

        // Assert
        Assert.Equal("soughtKey", exception.ParamName);
    }

    [Fact]
    public void Refusal_WithoutCodeOfItsOwn_HasNoCode()
    {
        // Act
        var exception = new ResourceNotFoundException(typeof(Order), 42);

        // Assert
        Assert.Null(exception.Code);
    }

    [Fact]
    public void Refusal_WithCodeOfItsOwn_HasIt()
    {
        // Act
        var exception = new OrderShippedException(42);

        // Assert
        Assert.Equal("order-shipped", exception.Code);
        Assert.Equal("The order '42' has already been shipped.", exception.Message);
    }

    [Fact]
    public void Refusal_BeforeLeavingItsOperation_HasNoOperation()
    {
        // Arrange
        var exception = new OrderShippedException(42);

        // Act and Assert
        Assert.Throws<InvalidOperationException>(() => exception.Operation);
        Assert.Throws<InvalidOperationException>(() => exception.OperationKind);
        Assert.Throws<InvalidOperationException>(() => exception.OperationIsCommand);
        Assert.Throws<InvalidOperationException>(() => exception.OperationIsQuery);
    }

    [Fact]
    public void Refusal_EmptyMessage_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => new ForbiddenOrderException(" "));

        // Assert
        Assert.Equal("message", exception.ParamName);
    }

    [Fact]
    public void Categories_AreRefusals()
    {
        // Assert
        Assert.True(typeof(OperationRefusedException).IsAssignableFrom(typeof(ResourceNotFoundException)));
        Assert.True(typeof(OperationRefusedException).IsAssignableFrom(typeof(RefusedByStateException)));
        Assert.True(typeof(OperationRefusedException).IsAssignableFrom(typeof(InvalidInputException)));
        Assert.True(typeof(OperationRefusedException).IsAssignableFrom(typeof(NotAllowedException)));
        Assert.True(typeof(OperationRefusedException).IsAbstract);
        Assert.True(typeof(RefusedByStateException).IsAbstract);
        Assert.True(typeof(NotAllowedException).IsAbstract);
    }

    private class Order;

    private class OrderShippedException(int orderId) : RefusedByStateException($"The order '{orderId}' has already been shipped.")
    {
        public override string Code => "order-shipped";
    }

    private class ForbiddenOrderException(string message) : NotAllowedException(message);
}
