using Microsoft.AspNetCore.Http;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;

/// <summary>
/// The options of <see cref="OperationRefusedControllerMiddleware"/>.
/// </summary>
public class OperationRefusedOptions
{
    /// <summary>
    /// The prefix of the <c>type</c> of the problem document of a refusal that has a code, which is this prefix followed
    /// by the code (<c>urn:example:problem:</c> gives <c>urn:example:problem:order-shipped</c>). It belongs to the
    /// application. <see langword="null"/> when the application has not configured one: a refusal with a code then
    /// cannot be answered.
    /// </summary>
    public string? ProblemTypePrefix { get; set; }

    /// <summary>
    /// The status code that answers a <c>NotAllowedException</c>: <c>403</c> by default. It has to be a client error
    /// (<c>4xx</c>).
    /// </summary>
    public int NotAllowedStatusCode { get; set; } = StatusCodes.Status403Forbidden;
}
