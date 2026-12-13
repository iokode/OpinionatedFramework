using System;

namespace IOKode.OpinionatedFramework.Operations.Exceptions;

/// <summary>
/// Represents an error in the way a query is defined.
/// </summary>
public class QueryDefinitionException(string message) : Exception(message);
