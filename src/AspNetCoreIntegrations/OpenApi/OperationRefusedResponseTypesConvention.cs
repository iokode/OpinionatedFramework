using System;
using System.Linq;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.OpenApi;

/// <summary>
/// Declares, on each action that invokes a command or a query (<see cref="SourceCommandAttribute"/>,
/// <see cref="SourceQueryAttribute"/>), the responses with which <see cref="OperationRefusedControllerMiddleware"/>
/// answers every category of refusal its kind of operation can produce, so that they are part of the description of
/// the API:
/// <list type="table">
/// <item><term><see cref="ResourceNotFoundException"/></term><description><c>404</c></description></item>
/// <item><term><see cref="RefusedByStateException"/></term><description><c>409</c></description></item>
/// <item>
/// <term><see cref="NotAllowedException"/></term>
/// <description><see cref="OperationRefusedOptions.NotAllowedStatusCode"/></description>
/// </item>
/// <item>
/// <term><see cref="InvalidInputException"/></term>
/// <description><c>422</c>, as a <see cref="ValidationProblemDetails"/>, only for a command, the only kind of
/// operation that throws it</description>
/// </item>
/// </list>
/// </summary>
/// <remarks>It is added to MVC by <see cref="OperationRefusedMvcOptionsSetup"/>.</remarks>
public class OperationRefusedResponseTypesConvention(OperationRefusedOptions options) : IApplicationModelConvention
{
    private const string ProblemContentType = "application/problem+json";

    /// <exception cref="ArgumentNullException"><paramref name="application"/> is <see langword="null"/>.</exception>
    /// <exception cref="Microsoft.Extensions.Options.OptionsValidationException">
    /// <see cref="OperationRefusedOptions.NotAllowedStatusCode"/> is not a client error (<c>4xx</c>).
    /// </exception>
    public void Apply(ApplicationModel application)
    {
        ArgumentNullException.ThrowIfNull(application);
        foreach (var action in application.Controllers.SelectMany(controller => controller.Actions))
        {
            Apply(action);
        }
    }

    private void Apply(ActionModel action)
    {
        var invokesCommand = action.Attributes.OfType<SourceCommandAttribute>().Any();
        var invokesQuery = action.Attributes.OfType<SourceQueryAttribute>().Any();
        if (!invokesCommand && !invokesQuery)
        {
            return;
        }

        AddResponse(action, typeof(ProblemDetails), StatusCodes.Status404NotFound);
        AddResponse(action, typeof(ProblemDetails), StatusCodes.Status409Conflict);
        AddResponse(action, typeof(ProblemDetails), options.GetNotAllowedStatusCode());
        if (invokesCommand)
        {
            AddResponse(action, typeof(ValidationProblemDetails), StatusCodes.Status422UnprocessableEntity);
        }
    }

    private static void AddResponse(ActionModel action, Type type, int statusCode)
    {
        action.Filters.Add(new ProducesResponseTypeAttribute(type, statusCode, ProblemContentType));
    }
}
