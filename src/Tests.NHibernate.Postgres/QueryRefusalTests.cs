using System;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using IOKode.OpinionatedFramework.Operations;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Operations.Queries;
using IOKode.OpinionatedFramework.Resources.Middlewares;
using IOKode.OpinionatedFramework.ServiceLocation;
using IOKode.OpinionatedFramework.Tests.NHibernate.Postgres.Config;
using IOKode.OpinionatedFramework.Tests.NHibernate.Postgres.Config.Queries;
using Xunit;
using Xunit.Abstractions;

namespace IOKode.OpinionatedFramework.Tests.NHibernate.Postgres;

[Collection(nameof(NHibernateTestsFixtureCollection))]
public class QueryRefusalTests(NHibernateTestsFixture fixture, ITestOutputHelper outputHelper)
    : NHibernateTestsBase(fixture, outputHelper)
{
    [Fact]
    public async Task QueryObject_ContextHasTheTypeOfTheQuery()
    {
        // Arrange
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, name) VALUES ('1', 'Ivan');");
        var queryExecutor = Locator.Resolve<IQueryExecutorFactory>().Create(typeof(QueryTypeCapturingMiddleware));

        // Act
        await queryExecutor.InvokeAsync(new GetUserNameQuery { Id = "1" }, CancellationToken.None);

        // Assert
        Assert.Equal(typeof(GetUserNameQuery), QueryTypeCapturingMiddleware.Captured);
    }

    [Fact]
    public async Task QueryRunFromSqlText_ContextHasNoTypeOfQuery()
    {
        // Arrange
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, name) VALUES ('1', 'Ivan');");
        var queryExecutor = Locator.Resolve<IQueryExecutorFactory>().Create(typeof(QueryTypeCapturingMiddleware));
        QueryTypeCapturingMiddleware.Captured = typeof(object);

        // Act
        await queryExecutor.QueryAsync<UserNameResult>("select name from users", null);

        // Assert
        Assert.Null(QueryTypeCapturingMiddleware.Captured);
    }

    [Fact]
    public async Task QueryObjectWithoutResult_IsARefusalOfTheQuery()
    {
        // Arrange
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, name) VALUES ('1', 'Ivan');");
        var queryExecutor = Locator.Resolve<IQueryExecutorFactory>().Create(typeof(ResourceNotFoundQueryMiddleware));

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            queryExecutor.InvokeAsync(new GetUserNameQuery { Id = "2" }, CancellationToken.None));

        // Assert
        Assert.Equal(typeof(GetUserNameQuery), exception.Operation);
        Assert.Equal(OperationKind.Query, exception.OperationKind);
        Assert.Equal(typeof(GetUserNameQueryResult), exception.SoughtType);
        Assert.Null(exception.SoughtKey);
        Assert.IsType<EmptyQueryResultException>(exception.InnerException);
    }

    [Fact]
    public async Task QueryRunFromSqlTextWithoutResult_IsARefusalOfAQueryWithoutType()
    {
        // Arrange
        var queryExecutor = Locator.Resolve<IQueryExecutorFactory>().Create(typeof(ResourceNotFoundQueryMiddleware));

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            queryExecutor.QuerySingleAsync<UserNameResult>("select name from users where id = '2'", null));

        // Assert
        Assert.Null(exception.Operation);
        Assert.Equal(OperationKind.Query, exception.OperationKind);
        Assert.Equal(typeof(UserNameResult), exception.SoughtType);
    }

    [Fact]
    public async Task RefusalOfAQueryInvokedFromACommand_IsANestedRefusal()
    {
        // Arrange
        var commandExecutor = new ContractImplementations.CommandExecutor.CommandExecutor(_ => { });

        // Act
        var exception = await Assert.ThrowsAsync<NestedRefusalException>(() =>
            commandExecutor.InvokeAsync(new GetMissingUserNameCommand(), CancellationToken.None));

        // Assert
        Assert.Equal(typeof(GetMissingUserNameCommand), exception.Operation);
        var refusal = Assert.IsType<ResourceNotFoundException>(exception.Refusal);
        Assert.Equal(typeof(GetUserNameQuery), refusal.Operation);
    }

    [Fact]
    public async Task QueryWithoutResultInsideACommand_IsTranslatedAsARefusalOfTheCommand()
    {
        // Arrange
        var commandExecutor = new ContractImplementations.CommandExecutor.CommandExecutor(options =>
            options.AddMiddleware<ResourceNotFoundCommandMiddleware>());

        // Act
        var exception = await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            commandExecutor.InvokeAsync(new GetMissingUserNameWithoutTranslationCommand(), CancellationToken.None));

        // Assert
        Assert.Equal(typeof(GetMissingUserNameWithoutTranslationCommand), exception.Operation);
        Assert.Equal(OperationKind.Command, exception.OperationKind);
        Assert.Equal(typeof(GetUserNameQueryResult), exception.SoughtType);
        Assert.Null(exception.SoughtKey);
    }

    public class UserNameResult
    {
        public required string Name { get; init; }
    }

    public class QueryTypeCapturingMiddleware : QueryMiddleware
    {
        public static Type? Captured { get; set; }

        public override async Task ExecuteAsync(IQueryExecutionContext executionContext,
            Operations.Queries.InvokeNextMiddlewareDelegate nextAsync)
        {
            Captured = executionContext.QueryType;
            await nextAsync();
        }
    }

    private class GetMissingUserNameCommand : Command
    {
        protected override async Task ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var queryExecutor = Locator.Resolve<IQueryExecutorFactory>().Create(typeof(ResourceNotFoundQueryMiddleware));
            await queryExecutor.InvokeAsync(new GetUserNameQuery { Id = "2" }, executionContext.CancellationToken);
        }
    }

    private class GetMissingUserNameWithoutTranslationCommand : Command
    {
        protected override async Task ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var queryExecutor = Locator.Resolve<IQueryExecutorFactory>().Create();
            await queryExecutor.InvokeAsync(new GetUserNameQuery { Id = "2" }, executionContext.CancellationToken);
        }
    }
}
