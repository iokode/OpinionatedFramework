using System;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;

/// <summary>
/// The options of <see cref="OperationRefusedControllerMiddleware"/>.
/// </summary>
public class OperationRefusedOptions
{
    /// <summary>
    /// Builds the <c>type</c> of the problem document of a refusal that has a
    /// <see cref="OperationRefusedException.Code"/>: a URI reference (RFC 3986) that identifies the problem type, such as
    /// <c>refusal =&gt; "urn:example:problem:" + refusal.Code</c>. It is called only for refusals with a code, and it
    /// belongs to the application. <see langword="null"/> when the application has not configured it: a refusal with a
    /// code then cannot be answered.
    /// </summary>
    public Func<OperationRefusedException, string>? ProblemType { get; set; }

    /// <summary>
    /// The status code that answers a <see cref="NotAllowedException"/>: <c>403</c> by default. It has to be a client
    /// error (<c>4xx</c>).
    /// </summary>
    public int NotAllowedStatusCode { get; set; } = StatusCodes.Status403Forbidden;

    /// <summary>
    /// <see cref="NotAllowedStatusCode"/>, once checked that it is a client error.
    /// </summary>
    /// <exception cref="OptionsValidationException"><see cref="NotAllowedStatusCode"/> is not a client error (<c>4xx</c>).</exception>
    internal int GetNotAllowedStatusCode()
    {
        if (NotAllowedStatusCode is < 400 or > 499)
        {
            throw new OptionsValidationException(Options.DefaultName, typeof(OperationRefusedOptions),
            [
                $"'{nameof(OperationRefusedOptions)}.{nameof(NotAllowedStatusCode)}' is '{NotAllowedStatusCode}', which is not a client error (4xx)."
            ]);
        }

        return NotAllowedStatusCode;
    }
}
