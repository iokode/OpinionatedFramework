using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;

/// <summary>
/// The refusal of an operation because someone else changed the same data while it was running. Nothing was saved, and
/// whoever asked can ask again, once they know the current state.
/// </summary>
public class ConcurrentChangeException : RefusedByStateException
{
    private const string ExceptionMessage = "Someone else changed the same data at the same time, so nothing was saved.";

    /// <param name="inner">The exception that caused the refusal.</param>
    public ConcurrentChangeException(Exception inner) : base(ExceptionMessage, inner)
    {
    }
}
