using System;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.Exceptions;

/// <summary>
/// The exception that is thrown when the metadata of an endpoint says more than once which parameter of the request
/// sets a property of its command (<see cref="CommandPropertyParameterAttribute"/>).
/// </summary>
public class DuplicateCommandPropertyParameterException : Exception
{
    /// <param name="endpoint">The display name of the endpoint.</param>
    /// <param name="propertyName">The name of the property of the command.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="propertyName"/> is <see langword="null"/>, empty or white space.
    /// </exception>
    public DuplicateCommandPropertyParameterException(string? endpoint, string propertyName)
        : base(BuildMessage(endpoint, propertyName))
    {
        Endpoint = endpoint;
        PropertyName = propertyName;
    }

    /// <summary>
    /// The display name of the endpoint, or <see langword="null"/> when it has none.
    /// </summary>
    public string? Endpoint { get; }

    /// <summary>
    /// The name of the property of the command.
    /// </summary>
    public string PropertyName { get; }

    private static string BuildMessage(string? endpoint, string propertyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        return $"The endpoint '{endpoint}' says more than once which parameter of the request sets the property '{propertyName}' of its command.";
    }
}
