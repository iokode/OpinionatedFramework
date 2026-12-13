using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;

/// <summary>
/// Answers each refusal of an operation (<see cref="OperationRefusedException"/>) with the status code of its category
/// and a problem document:
/// <list type="table">
/// <item><term><see cref="ResourceNotFoundException"/></term><description><c>404</c></description></item>
/// <item><term><see cref="RefusedByStateException"/></term><description><c>409</c></description></item>
/// <item><term><see cref="InvalidInputException"/></term><description><c>422</c></description></item>
/// <item>
/// <term><see cref="NotAllowedException"/></term>
/// <description><see cref="OperationRefusedOptions.NotAllowedStatusCode"/>, <c>403</c> by default</description>
/// </item>
/// </list>
/// </summary>
/// <remarks>
/// <para>
/// The <c>detail</c> of the problem document is the message of the refusal, except for an
/// <see cref="InvalidInputException"/>, whose message names types and paths of the code: it is answered as a validation
/// problem, with an entry per path of its errors, named after where its data came from in the request:
/// </para>
/// <list type="bullet">
/// <item>
/// data that a route or query string parameter set, by the name of that parameter, as MVC names its own model errors
/// (<c>code</c>, <c>filter.IsSingle</c>), as the <see cref="CommandPropertyParameterAttribute"/>s of the endpoint say;
/// </item>
/// <item>
/// any other data, from the JSON body, by its JSONPath (RFC 9535), with each property named as the serializer of MVC
/// names properties and each key of a dictionary as it names dictionary keys (<c>$.passenger.document.number</c>,
/// <c>$.seats[2].row</c>, <c>$.seatsByCode['a.b'].row</c>);
/// </item>
/// <item>an error about the whole command, under <c>$</c>, the root of the request.</item>
/// </list>
/// <para>
/// A refusal with a <see cref="OperationRefusedException.Code"/> has as <c>type</c> the URI that
/// <see cref="OperationRefusedOptions.ProblemType"/> builds for it; the <c>type</c> of one without a code is left to
/// the <see cref="ProblemDetailsFactory"/>, as for any other problem document of MVC. The document is created by the
/// <see cref="ProblemDetailsFactory"/>, so the customizations of the application apply to it.
/// </para>
/// <para>
/// The document is written as MVC writes the result of <see cref="ControllerBase.Problem(string, string, int?, string, string)"/>
/// and <see cref="ControllerBase.ValidationProblem()"/>: as an <see cref="ObjectResult"/>, through the output formatters
/// of MVC and their content negotiation.
/// </para>
/// <para>
/// It writes nothing when the response has already started, and any exception that is not a refusal goes on untouched.
/// </para>
/// </remarks>
public class OperationRefusedControllerMiddleware(IOptions<OperationRefusedOptions> options) : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (OperationRefusedException refusal)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            var problem = CreateProblem(context, refusal);
            context.Response.Clear();
            var result = new ObjectResult(problem) { StatusCode = problem.Status };
            await result.ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));
        }
    }

    private ProblemDetails CreateProblem(HttpContext context, OperationRefusedException refusal)
    {
        var factory = context.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var type = GetProblemType(refusal);
        return refusal switch
        {
            InvalidInputException invalidInput => factory.CreateValidationProblemDetails(context,
                GetModelState(context, invalidInput), StatusCodes.Status422UnprocessableEntity, type: type),
            ResourceNotFoundException => factory.CreateProblemDetails(context, StatusCodes.Status404NotFound,
                type: type, detail: refusal.Message),
            RefusedByStateException => factory.CreateProblemDetails(context, StatusCodes.Status409Conflict,
                type: type, detail: refusal.Message),
            NotAllowedException => factory.CreateProblemDetails(context, GetNotAllowedStatusCode(),
                type: type, detail: refusal.Message),
            _ => throw new UnreachableException($"Unknown category of refusal '{refusal.GetType()}'.")
        };
    }

    private int GetNotAllowedStatusCode()
    {
        var statusCode = options.Value.NotAllowedStatusCode;
        if (statusCode is < 400 or > 499)
        {
            throw new OptionsValidationException(Options.DefaultName, typeof(OperationRefusedOptions),
            [
                $"'{nameof(OperationRefusedOptions)}.{nameof(OperationRefusedOptions.NotAllowedStatusCode)}' is '{statusCode}', which is not a client error (4xx)."
            ]);
        }

        return statusCode;
    }

    /// <summary>
    /// The <c>type</c> of the problem document of <paramref name="refusal"/>, or <see langword="null"/> when it has no
    /// code, so that the <see cref="ProblemDetailsFactory"/> decides it.
    /// </summary>
    private string? GetProblemType(OperationRefusedException refusal)
    {
        if (refusal.Code is null)
        {
            return null;
        }

        var problemType = options.Value.ProblemType;
        if (problemType is null)
        {
            throw new InvalidOperationException(
                $"The refusal '{refusal.GetType()}' has the code '{refusal.Code}', but no way to build the type of its problem document is configured: set '{nameof(OperationRefusedOptions)}.{nameof(OperationRefusedOptions.ProblemType)}'.");
        }

        var type = problemType(refusal);
        if (string.IsNullOrWhiteSpace(type) || !Uri.IsWellFormedUriString(type, UriKind.RelativeOrAbsolute))
        {
            throw new InvalidProblemTypeException(refusal.GetType(), refusal.Code, type);
        }

        return type;
    }

    /// <summary>
    /// The errors of <paramref name="exception"/>, each under the name of where its data came from in the request.
    /// </summary>
    private static ModelStateDictionary GetModelState(HttpContext context, InvalidInputException exception)
    {
        var parametersByProperty = GetParametersByProperty(context);
        var jsonOptions = context.RequestServices.GetRequiredService<IOptions<MvcJsonOptions>>().Value.JsonSerializerOptions;
        var modelState = new ModelStateDictionary();
        foreach (var error in exception.Errors)
        {
            var key = error switch
            {
                ObjectValidationError => "$",
                PathValidationError pathError => GetKey(pathError.Path, parametersByProperty, jsonOptions),
                _ => throw new UnreachableException($"Unknown validation error '{error.GetType()}'.")
            };
            modelState.AddModelError(key, error.Message);
        }

        return modelState;
    }

    /// <summary>
    /// The parameters of the route and of the query string of the action, by the name of the property of the command
    /// each one sets, as the <see cref="CommandPropertyParameterAttribute"/>s of the endpoint say.
    /// </summary>
    private static Dictionary<string, string> GetParametersByProperty(HttpContext context)
    {
        var parametersByProperty = new Dictionary<string, string>(StringComparer.Ordinal);
        var attributes = context.GetEndpoint()?.Metadata.GetOrderedMetadata<CommandPropertyParameterAttribute>() ?? [];
        foreach (var attribute in attributes)
        {
            if (!parametersByProperty.TryAdd(attribute.PropertyName, attribute.ParameterName))
            {
                throw new DuplicateCommandPropertyParameterException(context.GetEndpoint()!.DisplayName,
                    attribute.PropertyName);
            }
        }

        return parametersByProperty;
    }

    private static string GetKey(ValidationPath path, IReadOnlyDictionary<string, string> parametersByProperty,
        JsonSerializerOptions jsonOptions)
    {
        if (path.Segments[0] is PropertyPathSegment first
            && parametersByProperty.TryGetValue(first.Name, out var parameterName))
        {
            return GetModelName(parameterName, path.Segments.Skip(1));
        }

        return GetJsonPath(path.Segments, jsonOptions);
    }

    /// <summary>
    /// The name MVC gives to the data of a model bound from the route or the query string.
    /// </summary>
    private static string GetModelName(string parameterName, IEnumerable<ValidationPathSegment> segments)
    {
        var builder = new StringBuilder(parameterName);
        foreach (var segment in segments)
        {
            switch (segment)
            {
                case PropertyPathSegment property:
                    builder.Append('.').Append(property.Name);
                    break;
                case IndexPathSegment index:
                    builder.Append('[').Append(index.Index.ToString(CultureInfo.InvariantCulture)).Append(']');
                    break;
                case KeyPathSegment key:
                    builder.Append('[').Append(key.KeyText).Append(']');
                    break;
                default:
                    throw new UnreachableException($"Unknown validation path segment '{segment.GetType()}'.");
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// The JSONPath (RFC 9535) of the data in the JSON body: dot notation for a member name that it can hold, and
    /// bracket notation, escaped as a Normalized Path escapes it, for any other.
    /// </summary>
    private static string GetJsonPath(IEnumerable<ValidationPathSegment> segments, JsonSerializerOptions jsonOptions)
    {
        var builder = new StringBuilder("$");
        foreach (var segment in segments)
        {
            switch (segment)
            {
                case PropertyPathSegment property:
                    AppendMemberName(builder, jsonOptions.PropertyNamingPolicy?.ConvertName(property.Name) ?? property.Name);
                    break;
                case IndexPathSegment index:
                    builder.Append('[').Append(index.Index.ToString(CultureInfo.InvariantCulture)).Append(']');
                    break;
                case KeyPathSegment key:
                    AppendMemberName(builder, GetDictionaryKeyName(key.Key, jsonOptions));
                    break;
                default:
                    throw new UnreachableException($"Unknown validation path segment '{segment.GetType()}'.");
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// The member name the serializer writes for a key of a dictionary.
    /// </summary>
    private static string GetDictionaryKeyName(object key, JsonSerializerOptions jsonOptions)
    {
        var dictionary = (IDictionary) Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(key.GetType(), typeof(int)))!;
        dictionary.Add(key, 0);
        using var document = JsonSerializer.SerializeToDocument(dictionary, dictionary.GetType(), jsonOptions);
        return document.RootElement.EnumerateObject().Single().Name;
    }

    private static void AppendMemberName(StringBuilder builder, string name)
    {
        if (IsMemberNameShorthand(name))
        {
            builder.Append('.').Append(name);
            return;
        }

        builder.Append("['");
        foreach (var rune in name.EnumerateRunes())
        {
            switch (rune.Value)
            {
                case '\'':
                    builder.Append("\\'");
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\f':
                    builder.Append("\\f");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                case < 0x20:
                    builder.Append("\\u00").Append(rune.Value.ToString("x2", CultureInfo.InvariantCulture));
                    break;
                default:
                    builder.Append(rune.ToString());
                    break;
            }
        }

        builder.Append("']");
    }

    /// <summary>
    /// Whether <paramref name="name"/> matches <c>member-name-shorthand</c> of RFC 9535: a letter, <c>_</c> or a
    /// non-ASCII character, followed by any of them or digits.
    /// </summary>
    private static bool IsMemberNameShorthand(string name)
    {
        var isFirst = true;
        foreach (var rune in name.EnumerateRunes())
        {
            var value = rune.Value;
            var isNameFirst = value is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '_' or >= 0x80;
            var isDigit = value is >= '0' and <= '9';
            if (!(isNameFirst || (!isFirst && isDigit)))
            {
                return false;
            }

            isFirst = false;
        }

        return !isFirst;
    }
}
