using System;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Persistence;

public class EntitySetExceptionsTests
{
    [Fact]
    public void EntityNotFound_SaysTheTypeOfTheEntityAndTheId()
    {
        // Act
        var exception = new EntityNotFoundException(typeof(Product), 42);

        // Assert
        Assert.Equal(typeof(Product), exception.EntityType);
        Assert.Equal(42, exception.AttemptedId);
        Assert.Equal("No entity of 'IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Persistence.EntitySetExceptionsTests+Product' was found with the ID '42'.", exception.Message);
    }

    [Fact]
    public void EntityNotFound_TypeThatIsNotAnEntity_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => new EntityNotFoundException(typeof(string), 42));

        // Assert
        Assert.Equal("entityType", exception.ParamName);
    }

    [Fact]
    public void EntityNotFound_NullId_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new EntityNotFoundException(typeof(Product), null!));

        // Assert
        Assert.Equal("attemptedId", exception.ParamName);
    }

    [Fact]
    public void EmptyResult_SaysTheTypeOfTheEntity()
    {
        // Act
        var exception = new EmptyResultException(typeof(Product));

        // Assert
        Assert.Equal(typeof(Product), exception.EntityType);
        Assert.Equal("The lookup of 'IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Persistence.EntitySetExceptionsTests+Product' returned no entity when at least one was expected.", exception.Message);
    }

    [Fact]
    public void EmptyResult_TypeThatIsNotAnEntity_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => new EmptyResultException(typeof(string)));

        // Assert
        Assert.Equal("entityType", exception.ParamName);
    }

    private class Product : Entity;
}
