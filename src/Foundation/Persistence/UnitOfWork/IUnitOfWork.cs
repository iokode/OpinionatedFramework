using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Ensuring;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.Exceptions;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Filters;

namespace IOKode.OpinionatedFramework.Persistence.UnitOfWork;

public interface IUnitOfWork : IAsyncDisposable
{
    public bool IsRolledBack { get; }
    
    public Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    
    /// <exception cref="InvalidOperationException">No transaction is active.</exception>
    /// <exception cref="ConcurrencyConflictException">
    /// There were changes not saved yet, and an entity they change was changed or deleted after this unit of work read it.
    /// </exception>
    public Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    
    public Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
    
    public bool IsTransactionActive { get; }
    
    public Task AddAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default) where TEntity : Entity;

    public Task DeleteAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default) where TEntity : Entity;

    public Task DeleteAsync<TEntity>(Filter filter, CancellationToken cancellationToken = default) where TEntity : Entity;
    
    public async Task DeleteAsync<TEntity, TId>(TId entityId, CancellationToken cancellationToken = default)
        where TEntity : Entity
        where TId : notnull
    {
        var entity = await GetEntitySet<TEntity>().GetByIdAsync(entityId, cancellationToken);
        await DeleteAsync(entity, cancellationToken);
    }

    public Task<bool> IsTrackedAsync<T>(T entity, CancellationToken cancellationToken = default) where T : Entity;
    
    public Task<TId?> GetEntityIdAsync<TEntity, TId>(TEntity entity, CancellationToken cancellationToken = default) where TEntity : Entity;

    public Task StopTrackingAsync<T>(T entity, CancellationToken cancellationToken = default) where T : Entity;

    /// <summary>
    /// Locks an entity until the active transaction ends and reads its current data, so that whatever is decided on it
    /// stays true until then. Any other unit of work that locks or changes the same entity waits.
    /// </summary>
    /// <remarks>
    /// The changes made to the entity that are not saved yet are lost, so it is locked before it is changed.
    /// </remarks>
    /// <param name="entity">The entity, which this unit of work tracks.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <exception cref="InvalidOperationException">
    /// No transaction is active, or this unit of work does not track the entity.
    /// </exception>
    /// <exception cref="ConcurrencyConflictException">The entity no longer exists.</exception>
    public Task LockAsync<T>(T entity, CancellationToken cancellationToken = default) where T : Entity;

    public Task<bool> HasChangesAsync(CancellationToken cancellationToken);
    
    /// <summary>
    /// Gets an entity set associated to this unit of work instance.
    /// </summary>
    /// <typeparam name="T">The type of the entity.</typeparam>
    /// <returns>The entity set.</returns>
    public IEntitySet<T> GetEntitySet<T>() where T : Entity;

    public Task<IReadOnlyCollection<T>> RawProjection<T>(string query, object? parameters = null, CancellationToken cancellationToken = default); 

    /// <summary>
    /// Gets a repository instance associated to this unit of work instance.
    /// </summary>
    /// <typeparam name="TRepository">The type of the repository.</typeparam>
    /// <exception cref="UnitOfWorkException"/>
    public TRepository GetRepository<TRepository>() where TRepository : Repository
    {
        var repository = (TRepository)GetRepository(typeof(TRepository));
        return repository;
    }

    /// <summary>
    /// Gets a repository instance associated to this unit of work instance.
    /// </summary>
    /// <param name="repositoryType">The type of the repository.</param>
    /// <exception cref="UnitOfWorkException"/>
    /// <exception cref="ArgumentException">Type is not repository.</exception>
    public Repository GetRepository(Type repositoryType);

    /// <summary>
    /// Persist tracked changes into the persistent storage.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <exception cref="ConcurrencyConflictException">
    /// An entity changed or was deleted after this unit of work read it. Whether a change is detected depends on how the
    /// entity is mapped.
    /// </exception>
    /// <exception cref="UnitOfWorkException"/>
    public Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Verifies that the provided type implements <see cref="Repository"/>.
    /// </summary>
    /// <param name="attemptedRepositoryType">The type to check for <see cref="Repository"/> implementation.</param>
    /// <exception cref="ArgumentException">Thrown when the provided '<paramref name="attemptedRepositoryType"/>' does not implement <see cref="Repository"/>.</exception>
    protected static void EnsureTypeIsRepository(Type attemptedRepositoryType)
    {
        Ensure.Type.IsAssignableTo(attemptedRepositoryType, typeof(Repository))
            .ElseThrowsIllegalArgument($"The provided type must be a subtype of {nameof(Repository)}.", nameof(attemptedRepositoryType));
    }
}