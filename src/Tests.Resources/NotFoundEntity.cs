using IOKode.OpinionatedFramework.Persistence.UnitOfWork;

namespace IOKode.OpinionatedFramework.Tests.Resources;

/// <summary>
/// An entity that is never found, looked up by <see cref="ResourceNotFoundCommand"/>.
/// </summary>
public class NotFoundEntity : Entity;
