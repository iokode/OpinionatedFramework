using System;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;

namespace IOKode.OpinionatedFramework.AspNetCoreIntegrations.Exceptions;

/// <summary>
/// The exception that is thrown when <see cref="OperationRefusedOptions.ProblemType"/> builds, for a refusal, something
/// that is not a URI reference.
/// </summary>
public class InvalidProblemTypeException : Exception
{
    /// <param name="refusalType">The type of the refusal.</param>
    /// <param name="code">The code of the refusal.</param>
    /// <param name="problemType">What <see cref="OperationRefusedOptions.ProblemType"/> built for it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="refusalType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is <see langword="null"/>, empty or white space.</exception>
    public InvalidProblemTypeException(Type refusalType, string code, string? problemType)
        : base(BuildMessage(refusalType, code, problemType))
    {
        RefusalType = refusalType;
        Code = code;
        ProblemType = problemType;
    }

    /// <summary>
    /// The type of the refusal.
    /// </summary>
    public Type RefusalType { get; }

    /// <summary>
    /// The code of the refusal.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// What <see cref="OperationRefusedOptions.ProblemType"/> built for the refusal.
    /// </summary>
    public string? ProblemType { get; }

    private static string BuildMessage(Type refusalType, string code, string? problemType)
    {
        ArgumentNullException.ThrowIfNull(refusalType);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var built = problemType is null ? "null" : $"'{problemType}'";
        return $"'{nameof(OperationRefusedOptions)}.{nameof(OperationRefusedOptions.ProblemType)}' built {built} for the refusal '{refusalType}' with the code '{code}', which is not a URI reference.";
    }
}
