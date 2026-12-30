using System;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using IOKode.OpinionatedFramework.ContractImplementations.NHibernate.UnitOfWork;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork;
using IOKode.OpinionatedFramework.Persistence.UnitOfWork.Exceptions;
using IOKode.OpinionatedFramework.Resources.Middlewares;
using IOKode.OpinionatedFramework.Tests.NHibernate.Postgres.Config;
using IOKode.OpinionatedFramework.Tests.NHibernate.Postgres.Config.Entities;
using NHibernate;
using Xunit;
using Xunit.Abstractions;

namespace IOKode.OpinionatedFramework.Tests.NHibernate.Postgres;

[Collection(nameof(NHibernateTestsFixtureCollection))]
public class ConcurrencyTests(NHibernateTestsFixture fixture, ITestOutputHelper outputHelper)
    : NHibernateTestsBase(fixture, outputHelper)
{
    [Theory]
    [InlineData("UPDATE Users SET name = 'Marta';")]
    [InlineData("DELETE FROM Users;")]
    public async Task EntityChangedByAnother_SaveChanges_ThrowsConflict(string otherChange)
    {
        // Arrange
        await InsertUserAsync();
        await using IUnitOfWork unitOfWork = new UnitOfWork(configuration.BuildSessionFactory());
        var user = await unitOfWork.GetRepository<UserRepository>().GetByIdAsync("1");
        await npgsqlClient.ExecuteAsync(otherChange);
        user.Username = "Javier";

        // Act
        var conflict = await Assert.ThrowsAsync<ConcurrencyConflictException>(() => unitOfWork.SaveChangesAsync(default));

        // Assert
        Assert.Equal(typeof(User).FullName, conflict.EntityName);
        Assert.Equal("1", conflict.EntityId);
        Assert.IsAssignableFrom<StaleStateException>(conflict.InnerException);
        Assert.Equal(0, await npgsqlClient.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Users WHERE name = 'Javier';"));
    }

    [Fact]
    public async Task EntityChangedByAnother_Commit_ThrowsConflict()
    {
        // Arrange
        await InsertUserAsync();
        await using IUnitOfWork unitOfWork = new UnitOfWork(configuration.BuildSessionFactory());
        await unitOfWork.BeginTransactionAsync();
        var user = await unitOfWork.GetRepository<UserRepository>().GetByIdAsync("1");
        await npgsqlClient.ExecuteAsync("UPDATE Users SET name = 'Marta';");
        user.Username = "Javier";

        // Act & Assert
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => unitOfWork.CommitTransactionAsync());
    }

    [Fact]
    public async Task ConflictInsideACommand_IsTranslatedAsARefusalOfTheCommand()
    {
        // Arrange
        await InsertUserAsync();
        var commandExecutor = new ContractImplementations.CommandExecutor.CommandExecutor(options =>
            options.AddMiddleware<ConcurrencyConflictCommandMiddleware>());
        var command = new RenameUserCommand(new UnitOfWork(configuration.BuildSessionFactory()),
            () => npgsqlClient.ExecuteAsync("UPDATE Users SET name = 'Marta';"));

        // Act
        var refusal = await Assert.ThrowsAsync<ConcurrentChangeException>(() =>
            commandExecutor.InvokeAsync(command, CancellationToken.None));

        // Assert
        Assert.Equal(typeof(RenameUserCommand), refusal.Operation);
        Assert.IsType<ConcurrencyConflictException>(refusal.InnerException);
    }

    [Fact]
    public async Task Lock_ReadsTheCurrentDataAndMakesAnotherWait()
    {
        // Arrange
        await InsertUserAsync();
        var sessionFactory = configuration.BuildSessionFactory();
        await using IUnitOfWork first = new UnitOfWork(sessionFactory);
        await using IUnitOfWork second = new UnitOfWork(sessionFactory);
        await first.BeginTransactionAsync();
        await second.BeginTransactionAsync();
        var userOfFirst = await first.GetRepository<UserRepository>().GetByIdAsync("1");
        var userOfSecond = await second.GetRepository<UserRepository>().GetByIdAsync("1");

        // Act
        await first.LockAsync(userOfFirst);
        var lockOfSecond = second.LockAsync(userOfSecond);
        await Task.WhenAny(lockOfSecond, Task.Delay(500));
        var secondWaited = !lockOfSecond.IsCompleted;
        userOfFirst.Username = "Marta";
        await first.SaveChangesAsync(default);
        await first.CommitTransactionAsync();
        await lockOfSecond;

        // Assert
        Assert.True(secondWaited);
        Assert.Equal("Marta", userOfSecond.Username);

        userOfSecond.Username = "Javier";
        await second.SaveChangesAsync(default);
        await second.CommitTransactionAsync();
        Assert.Equal("Javier", await npgsqlClient.ExecuteScalarAsync<string>("SELECT name FROM Users;"));
    }

    [Fact]
    public async Task Lock_DeletedEntity_ThrowsConflict()
    {
        // Arrange
        await InsertUserAsync();
        await using IUnitOfWork unitOfWork = new UnitOfWork(configuration.BuildSessionFactory());
        await unitOfWork.BeginTransactionAsync();
        var user = await unitOfWork.GetRepository<UserRepository>().GetByIdAsync("1");
        await npgsqlClient.ExecuteAsync("DELETE FROM Users;");

        // Act & Assert
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => unitOfWork.LockAsync(user));
    }

    [Fact]
    public async Task Lock_WithoutTransaction_IsAnInvalidOperation()
    {
        // Arrange
        await InsertUserAsync();
        await using IUnitOfWork unitOfWork = new UnitOfWork(configuration.BuildSessionFactory());
        var user = await unitOfWork.GetRepository<UserRepository>().GetByIdAsync("1");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.LockAsync(user));
    }

    [Fact]
    public async Task Lock_EntityNotTracked_IsAnInvalidOperation()
    {
        // Arrange
        await using IUnitOfWork unitOfWork = new UnitOfWork(configuration.BuildSessionFactory());
        await unitOfWork.BeginTransactionAsync();
        var user = new User { Username = "Ivan", EmailAddress = "ivan@example.com", IsActive = true };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.LockAsync(user));
    }

    private async Task InsertUserAsync()
    {
        await npgsqlClient.ExecuteAsync("INSERT INTO Users (id, name, email, is_active) VALUES ('1', 'Ivan', 'ivan@example.com', true);");
    }

    private class RenameUserCommand(IUnitOfWork unitOfWork, Func<Task> changeByAnotherAsync) : Command
    {
        protected override async Task ExecuteAsync(ICommandExecutionContext executionContext)
        {
            await using var _ = unitOfWork;
            var user = await unitOfWork.GetRepository<UserRepository>().GetByIdAsync("1", executionContext.CancellationToken);
            await changeByAnotherAsync();
            user.Username = "Javier";
            await unitOfWork.SaveChangesAsync(executionContext.CancellationToken);
        }
    }
}
