namespace IOKode.OpinionatedFramework.Operations;

/// <summary>
/// The kind of an operation.
/// </summary>
public enum OperationKind
{
    /// <summary>
    /// An operation that changes the state of the application.
    /// </summary>
    Command,

    /// <summary>
    /// An operation that reads the state of the application.
    /// </summary>
    Query
}
