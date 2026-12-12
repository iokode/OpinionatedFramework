using System;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.Exceptions;

/// <summary>
/// The exception that is thrown when a refusal has a code and the application has not configured how to build the
/// <c>type</c> of its problem document from it.
/// </summary>
public class ProblemTypeNotConfiguredException : Exception
{
    /// <param name="refusalType">The type of the refusal.</param>
    /// <param name="code">The code of the refusal.</param>
    /// <exception cref="ArgumentNullException"><paramref name="refusalType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is <see langword="null"/>, empty or white space.</exception>
    public ProblemTypeNotConfiguredException(Type refusalType, string code) : base(BuildMessage(refusalType, code))
    {
        RefusalType = refusalType;
        Code = code;
    }

    /// <summary>
    /// The type of the refusal.
    /// </summary>
    public Type RefusalType { get; }

    /// <summary>
    /// The code of the refusal.
    /// </summary>
    public string Code { get; }

    private static string BuildMessage(Type refusalType, string code)
    {
        ArgumentNullException.ThrowIfNull(refusalType);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return $"The refusal '{refusalType}' has the code '{code}', but no prefix of the problem types is configured to build its type: set '{nameof(OperationRefusedOptions)}.{nameof(OperationRefusedOptions.ProblemTypePrefix)}'.";
    }
}
