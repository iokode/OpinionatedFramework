using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.Operations.Queries;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.Exceptions;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.QueryBuilder.Filters;
using IOKode.OpinionatedFramework.ServiceLocation;
using NHibernate;

namespace IOKode.OpinionatedFramework.ContractImplementations.NHibernate.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, Repository> repositories = new();
    private readonly ISession session;
    private ITransaction? transaction;
    private bool isRollbacked;

    public UnitOfWork(ISessionFactory sessionFactory)
    {
        this.session = sessionFactory.OpenSession();
    }

    public bool IsRolledBack => this.isRollbacked;

    public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        ThrowsIfRolledBack();

        this.transaction = this.session.BeginTransaction();
        return Task.CompletedTask;
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        ThrowsIfRolledBack();

        if (this.transaction is null)
        {
            throw new InvalidOperationException("No transaction is active.");
        }

        await TranslateConflictsAsync(() => this.transaction.CommitAsync(cancellationToken));
        this.transaction.Dispose();
        this.transaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        ThrowsIfRolledBack();

        if (this.transaction is null)
        {
            throw new InvalidOperationException("No transaction is active.");
        }

        await this.transaction.RollbackAsync(cancellationToken);
        this.transaction.Dispose();
        this.transaction = null;
        this.session.Clear();
        await DisposeAsync();
        this.isRollbacked = true;
    }

    public bool IsTransactionActive
    {
        get
        {
            ThrowsIfRolledBack();
            return this.transaction is { IsActive: true };
        }
    }

    public async Task AddAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        ThrowsIfRolledBack();
        await this.session.PersistAsync(entity, cancellationToken);
    }

    public async Task DeleteAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        ThrowsIfRolledBack();
        await this.session.DeleteAsync(entity, cancellationToken);
    }

    public async Task DeleteAsync<TEntity>(Filter filter, CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        ThrowsIfRolledBack();

        var filterBuilder = new FilterHqlBuilder();
        string predicate = filterBuilder.Build(filter);
        string entityName = this.session.SessionFactory.GetClassMetadata(typeof(TEntity))?.EntityName
            ?? throw new MappingException($"Type '{typeof(TEntity).FullName}' is not mapped as an entity.");
        var query = this.session.CreateQuery($"delete from {entityName} where {predicate}");

        foreach ((string name, object value) in filterBuilder.Parameters)
        {
            query.SetParameter(name, value);
        }

        await query.ExecuteUpdateAsync(cancellationToken);
    }

    public Task<bool> IsTrackedAsync<T>(T entity, CancellationToken cancellationToken = default) where T : Entity
    {
        ThrowsIfRolledBack();
        return Task.FromResult(session.Contains(entity));
    }

    public Task<TId?> GetEntityIdAsync<TEntity, TId>(TEntity entity, CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        // todo catch exceptions and create own exceptions
        return Task.FromResult((TId?)this.session.GetIdentifier(entity));
    }

    public async Task StopTrackingAsync<T>(T entity, CancellationToken cancellationToken = default) where T : Entity
    {
        ThrowsIfRolledBack();
        await this.session.EvictAsync(entity, cancellationToken);
    }

    public async Task LockAsync<T>(T entity, CancellationToken cancellationToken = default) where T : Entity
    {
        ThrowsIfRolledBack();

        if (!IsTransactionActive)
        {
            throw new InvalidOperationException("No transaction is active, so the entity cannot be locked.");
        }

        if (!this.session.Contains(entity))
        {
            throw new InvalidOperationException("The unit of work does not track the entity, so it cannot be locked.");
        }

        try
        {
            await this.session.RefreshAsync(entity, LockMode.Upgrade, cancellationToken);
        }
        catch (UnresolvableObjectException exception)
        {
            throw new ConcurrencyConflictException(exception.EntityName, exception.Identifier, exception);
        }
    }

    public async Task<bool> HasChangesAsync(CancellationToken cancellationToken)
    {
        ThrowsIfRolledBack();
        return await this.session.IsDirtyAsync(cancellationToken);
    }

    public IEntitySet<T> GetEntitySet<T>() where T : Entity
    {
        ThrowsIfRolledBack();
        return new EntitySet<T>(this.session);
    }

    public async Task<IReadOnlyCollection<T>> RawProjection<T>(string query, object? parameters = null, CancellationToken cancellationToken = default)
    {
        ThrowsIfRolledBack();

        var queryExecutor = Locator.Resolve<IQueryExecutor>();
        var results = await queryExecutor.QueryAsync<T>(query, parameters, GetTransaction(), cancellationToken);
        return results;
    }

    public Repository GetRepository(Type repositoryType)
    {
        ThrowsIfRolledBack();
        IUnitOfWork.EnsureTypeIsRepository(repositoryType);

        if (this.repositories.TryGetValue(repositoryType, out var repo))
        {
            return repo;
        }

        // Create an instance of the repository. This assumes the repository has
        // a parameterless constructor or a constructor we can access non-publicly.
        repo = (Repository)Activator.CreateInstance(repositoryType, nonPublic: true)!;

        // Use reflection to set the UnitOfWork property.
        // The property is defined on the Repository base class, so we reflect on typeof(Repository).
        // The compiler generates a backing field named `<UnitOfWork>k__BackingField` for auto-properties.
        var field = typeof(Repository).GetField("unitOfWork", BindingFlags.Instance | BindingFlags.NonPublic);

        if (field is null)
        {
            throw new UnreachableException("Could not find the 'unitOfWork' field.");
        }

        // Set the field value to the current IUnitOfWork instance
        field.SetValue(repo, this);

        this.repositories[repositoryType] = repo;
        return repo;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        ThrowsIfRolledBack();
        bool isTransaction = IsTransactionActive;

        if (!isTransaction)
        {
            await BeginTransactionAsync(cancellationToken);
        }

        await TranslateConflictsAsync(() => this.session.FlushAsync(cancellationToken));

        if (!isTransaction)
        {
            await CommitTransactionAsync(cancellationToken);
        }
    }

    private static async Task TranslateConflictsAsync(Func<Task> writeAsync)
    {
        try
        {
            await writeAsync();
        }
        catch (StaleObjectStateException exception)
        {
            throw new ConcurrencyConflictException(exception.EntityName, exception.Identifier, exception);
        }
        catch (StaleStateException exception)
        {
            throw new ConcurrencyConflictException(null, null, exception);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!this.IsRolledBack && this.IsTransactionActive)
        {
            await this.transaction!.RollbackAsync();
        }

        this.transaction?.Dispose();
        this.session.Dispose();
    }

    private void ThrowsIfRolledBack()
    {
        if (IsRolledBack)
        {
            throw new UnitOfWorkRolledBackException();
        }
    }

    private IDbTransaction? GetTransaction()
    {
        // http://ayende.com/blog/1583/i-hate-this-code
        using var command = this.session.Connection.CreateCommand();
        this.session.GetCurrentTransaction()?.Enlist(command);
        return command.Transaction;
    }
}
