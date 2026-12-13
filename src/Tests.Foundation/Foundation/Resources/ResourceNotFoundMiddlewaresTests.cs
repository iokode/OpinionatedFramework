using System;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Exceptions;
using IOKode.OpinionatedFramework.Resources.Middlewares;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.Foundation.Foundation.Resources;

public class ResourceNotFoundMiddlewaresTests
{
    [Fact]
    public async Task Command_EntityNotFound_TranslatesWithTheTypeAndTheId()
    {
        // Arrange
        var lookup = new EntityNotFoundException(typeof(Product), 42);

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            new ResourceNotFoundCommandMiddleware().ExecuteAsync(null!, () => throw lookup));

        // Assert
        Assert.Equal(typeof(Product), exception.SoughtType);
        Assert.Equal(42, exception.SoughtKey);
        Assert.Same(lookup, exception.InnerException);
    }

    [Fact]
    public async Task Command_EmptyResult_TranslatesWithTheTypeAndWithoutKey()
    {
        // Arrange
        var lookup = new EmptyResultException(typeof(Product));

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            new ResourceNotFoundCommandMiddleware().ExecuteAsync(null!, () => throw lookup));

        // Assert
        Assert.Equal(typeof(Product), exception.SoughtType);
        Assert.Null(exception.SoughtKey);
        Assert.Same(lookup, exception.InnerException);
    }

    [Fact]
    public async Task Command_EmptyQueryResult_TranslatesWithTheTypeOfTheResultAndWithoutKey()
    {
        // Arrange
        var lookup = new EmptyQueryResultException(typeof(ProductResult));

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            new ResourceNotFoundCommandMiddleware().ExecuteAsync(null!, () => throw lookup));

        // Assert
        Assert.Equal(typeof(ProductResult), exception.SoughtType);
        Assert.Null(exception.SoughtKey);
        Assert.Same(lookup, exception.InnerException);
    }

    [Fact]
    public async Task Command_OtherException_IsNotTranslated()
    {
        // Arrange
        var other = new NonUniqueQueryResultException(typeof(ProductResult));

        // Act
        var exception = await Assert.ThrowsAsync<NonUniqueQueryResultException>(() =>
            new ResourceNotFoundCommandMiddleware().ExecuteAsync(null!, () => throw other));

        // Assert
        Assert.Same(other, exception);
    }

    [Fact]
    public async Task Query_EmptyQueryResult_TranslatesWithTheTypeOfTheResultAndWithoutKey()
    {
        // Arrange
        var lookup = new EmptyQueryResultException(typeof(ProductResult));

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            new ResourceNotFoundQueryMiddleware().ExecuteAsync(null!, () => throw lookup));

        // Assert
        Assert.Equal(typeof(ProductResult), exception.SoughtType);
        Assert.Null(exception.SoughtKey);
        Assert.Same(lookup, exception.InnerException);
    }

    [Fact]
    public async Task Query_OtherException_IsNotTranslated()
    {
        // Arrange
        var other = new NonUniqueQueryResultException(typeof(ProductResult));

        // Act
        var exception = await Assert.ThrowsAsync<NonUniqueQueryResultException>(() =>
            new ResourceNotFoundQueryMiddleware().ExecuteAsync(null!, () => throw other));

        // Assert
        Assert.Same(other, exception);
    }

    private class Product : Entity;

    private record ProductResult;
}
