using System;
using System.IO;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Exceptions;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.ResourceControllers;

/// <summary>
/// The errors of configuration and of metadata of <see cref="OperationRefusedControllerMiddleware"/>.
/// </summary>
public class OperationRefusedControllerMiddlewareTests
{
    [Fact]
    public async Task RefusalWithCode_WithoutProblemTypeConfigured_ThrowsInvalidOperation()
    {
        // Arrange
        var middleware = new OperationRefusedControllerMiddleware(Options.Create(new OperationRefusedOptions()));

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            middleware.InvokeAsync(CreateContext(), _ => throw new OrderShippedException()));

        // Assert
        Assert.Equal(
            "The refusal 'IOKode.OpinionatedFramework.Tests.ResourceControllers.OperationRefusedControllerMiddlewareTests+OrderShippedException' has the code 'order-shipped', but no way to build the type of its problem document is configured: set 'OperationRefusedOptions.ProblemType'.",
            exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a uri")]
    [InlineData(null)]
    public async Task RefusalWithCode_ProblemTypeThatIsNotAUriReference_ThrowsInvalidProblemType(string? problemType)
    {
        // Arrange
        var options = new OperationRefusedOptions { ProblemType = _ => problemType! };
        var middleware = new OperationRefusedControllerMiddleware(Options.Create(options));

        // Act
        var exception = await Assert.ThrowsAsync<InvalidProblemTypeException>(() =>
            middleware.InvokeAsync(CreateContext(), _ => throw new OrderShippedException()));

        // Assert
        Assert.Equal(typeof(OrderShippedException), exception.RefusalType);
        Assert.Equal("order-shipped", exception.Code);
        Assert.Equal(problemType, exception.ProblemType);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(399)]
    [InlineData(500)]
    public async Task NotAllowed_WithStatusCodeThatIsNotAClientError_ThrowsOptionsValidation(int statusCode)
    {
        // Arrange
        var options = new OperationRefusedOptions { NotAllowedStatusCode = statusCode };
        var middleware = new OperationRefusedControllerMiddleware(Options.Create(options));

        // Act
        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            middleware.InvokeAsync(CreateContext(), _ => throw new ForbiddenException()));

        // Assert
        Assert.Equal(typeof(OperationRefusedOptions), exception.OptionsType);
    }

    [Fact]
    public async Task InvalidInput_EndpointThatSaysTwiceWhichParameterSetsAProperty_ThrowsDuplicateCommandPropertyParameter()
    {
        // Arrange
        var middleware = new OperationRefusedControllerMiddleware(Options.Create(new OperationRefusedOptions()));
        var context = CreateContext();
        context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(
            new CommandPropertyParameterAttribute("Code", "code"),
            new CommandPropertyParameterAttribute("Code", "id")), "GET /users/{code}"));
        var errors = new ValidationErrors();
        errors.Add("Code", "The code must be positive.");

        // Act
        var exception = await Assert.ThrowsAsync<DuplicateCommandPropertyParameterException>(() =>
            middleware.InvokeAsync(context, _ => throw new InvalidInputException(new object(), errors)));

        // Assert
        Assert.Equal("GET /users/{code}", exception.Endpoint);
        Assert.Equal("Code", exception.PropertyName);
    }

    private static DefaultHttpContext CreateContext()
    {
        var services = new ServiceCollection();
        services.AddControllers();
        return new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider(),
            Response = { Body = new MemoryStream() }
        };
    }

    private class OrderShippedException() : RefusedByStateException("The order has already been shipped.")
    {
        public override string Code => "order-shipped";
    }

    private class ForbiddenException() : NotAllowedException("Whoever asked may not do this.");
}
