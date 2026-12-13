using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.ResourceControllers;

/// <summary>
/// How each refusal of an operation is answered.
/// </summary>
public partial class ResourceControllersTests
{
    [Fact]
    public async Task EntityNotFound_Returns404WithTheTypeAndTheKeyInItsDetail()
    {
        // Act
        var response = await this.client.GetAsync("/not-found-commands/id-123");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.Equal("No 'NotFoundEntity' was found with the key '123'.", problem.GetProperty("detail").GetString());
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task EmptyResultOfACommand_Returns404WithTheType()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/find-empty", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("No 'NotFoundEntity' was found.", problem.GetProperty("detail").GetString());
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task EmptyQueryResultOfACommand_Returns404WithTheTypeOfTheResult()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/query-empty", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("No 'ShipmentResult' was found.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task EmptyQueryResultOfAQuery_Returns404WithTheTypeOfTheResult()
    {
        // Act
        var response = await this.client.GetAsync("/not-found-queries/id-123");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("No 'ResourceNotFoundQueryResult' was found.", problem.GetProperty("detail").GetString());
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task ResourceNotFoundWithCode_Returns404WithTheTypeBuiltForIt()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/id-5/track", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("urn:example:problem:shipment-not-found", problem.GetProperty("type").GetString());
        Assert.Equal("No 'Shipment' was found with the key '5'.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task RefusedByStateWithCode_Returns409WithTheTypeBuiltForIt()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/id-5/ship", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal(409, problem.GetProperty("status").GetInt32());
        Assert.Equal("https://docs.example.com/conflicts/order-shipped", problem.GetProperty("type").GetString());
        Assert.Equal("The order '5' has already been shipped.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task RefusedByStateWithoutCode_Returns409WithTheTypeOfMvc()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/id-5/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.10", problem.GetProperty("type").GetString());
        Assert.Equal("The order '5' is locked.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task NotAllowedWithoutCode_Returns403WithTheTypeOfMvc()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/id-5/approve", null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal(403, problem.GetProperty("status").GetInt32());
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.4", problem.GetProperty("type").GetString());
        Assert.Equal("Whoever asked may not approve orders.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task NotAllowedWithCode_Returns403WithTheTypeBuiltForIt()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/id-5/audit", null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("urn:example:problem:audit-forbidden", problem.GetProperty("type").GetString());
        Assert.Equal("Whoever asked may not audit orders.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task NotAllowed_WithItsStatusCodeConfigured_ReturnsIt()
    {
        // Act
        var response = await this.clientWithOtherRefusalOptions.PatchAsync("/orders/id-5/approve", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problem.GetProperty("type").GetString());
        Assert.Equal("Whoever asked may not approve orders.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Refusal_IsCustomizedByTheApplication()
    {
        // Act
        var response = await this.clientWithOtherRefusalOptions.PatchAsync("/orders/id-5/cancel", null);

        // Assert
        var problem = await ReadRefusalProblemAsync(response);
        Assert.True(problem.GetProperty("customized").GetBoolean());
    }

    [Fact]
    public async Task InvalidInput_IsCustomizedByTheApplication()
    {
        // Act
        var response = await this.clientWithOtherRefusalOptions.GetAsync("/users/code-0");

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.True(problem.GetProperty("customized").GetBoolean());
        Assert.True(problem.TryGetProperty("errors", out _));
    }

    [Fact]
    public async Task RefusalWithCode_WithoutProblemTypeConfigured_Returns500()
    {
        // Act
        var response = await this.clientWithOtherRefusalOptions.PatchAsync("/orders/id-5/ship", null);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task RefusalWithoutCode_WithoutProblemTypeConfigured_ReturnsItsStatusCode()
    {
        // Act
        var response = await this.clientWithOtherRefusalOptions.PatchAsync("/orders/id-5/cancel", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task InvalidInput_Returns422AsAValidationProblemWithTheTypeOfMvc()
    {
        // Act
        var response = await this.client.GetAsync("/users/code-0");

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal(422, problem.GetProperty("status").GetInt32());
        Assert.Equal("https://tools.ietf.org/html/rfc4918#section-11.2", problem.GetProperty("type").GetString());
        Assert.False(problem.TryGetProperty("detail", out _));
        var errors = problem.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
        Assert.Equal(["The code must be positive."], errors["code"]);
    }

    [Fact]
    public async Task RefusalOfAnInvokedCommand_Returns500()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/id-5/invoke-shipped", null);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("An unexpected error occurred. Please contact support if the problem persists.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task InvalidOperation_Returns500WithItsMessageHidden()
    {
        // Act
        var response = await this.client.PatchAsync("/orders/fail", null);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var problem = await ReadRefusalProblemAsync(response);
        Assert.Equal("An unexpected error occurred. Please contact support if the problem persists.", problem.GetProperty("detail").GetString());
    }

    private static async Task<JsonElement> ReadRefusalProblemAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }
}
