using System;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations;

/// <summary>
/// Says, on an action that invokes a command, which parameter of the request (of the route or of the query string)
/// sets a property of the command. <see cref="Middlewares.OperationRefusedControllerMiddleware"/> reads it from the
/// metadata of the endpoint to name each error of an <c>InvalidInputException</c> after where its data came from in the
/// request. The resource controllers generator applies one per parameter.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class CommandPropertyParameterAttribute : Attribute
{
    /// <param name="propertyName">The name of the property of the command.</param>
    /// <param name="parameterName">The name of the parameter of the request that sets it.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="propertyName"/> or <paramref name="parameterName"/> is <see langword="null"/>, empty or white
    /// space.
    /// </exception>
    public CommandPropertyParameterAttribute(string propertyName, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        ArgumentException.ThrowIfNullOrWhiteSpace(parameterName);
        PropertyName = propertyName;
        ParameterName = parameterName;
    }

    /// <summary>
    /// The name of the property of the command.
    /// </summary>
    public string PropertyName { get; }

    /// <summary>
    /// The name of the parameter of the request that sets it.
    /// </summary>
    public string ParameterName { get; }
}
