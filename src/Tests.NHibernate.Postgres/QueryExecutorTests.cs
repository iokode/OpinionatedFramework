using System.Threading.Tasks;
using Dapper;
using IOKode.OpinionatedFramework.Ensuring;
using IOKode.OpinionatedFramework.Ensuring.Ensurers;
using IOKode.OpinionatedFramework.Operations.Exceptions;
using IOKode.OpinionatedFramework.Operations.Queries;
using IOKode.OpinionatedFramework.ServiceLocation;
using IOKode.OpinionatedFramework.Tests.NHibernate.Postgres.Config;
using Xunit;
using Xunit.Abstractions;

namespace IOKode.OpinionatedFramework.Tests.NHibernate.Postgres;

[Collection(nameof(NHibernateTestsFixtureCollection))]
public class QueryExecutorTests(NHibernateTestsFixture fixture, ITestOutputHelper outputHelper) : NHibernateTestsBase(fixture, outputHelper)
{
    [Fact]
    public async Task QueryWithComplexValueObject()
    {
        // Arrange
        var queryExecutor = Locator.Resolve<IQueryExecutor>();
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, country_code) VALUES ('1', 'EST');");

        // Act
        var result = await queryExecutor.QuerySingleAsync<UserResult>("select * from users where id = '1'");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("1", result.Id);
        Assert.Equal("EST", result.CountryCode.IsoCode);
    }
    
    [Fact]
    public async Task QueryWithCompositeValueObject()
    {
        // Arrange
        var queryExecutor = Locator.Resolve<IQueryExecutor>();
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, address) VALUES ('1', ('Fake St. 123', 'Springfield', 'USA'));");

        // Act
        var result = await queryExecutor.QuerySingleAsync<UserResult2>("select * from users where id = '1'");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("1", result.Id);
        Assert.Equal("USA", result.Address.CountryCode.IsoCode);
    }

    [Fact]
    public async Task QuerySingle_NoResult_ThrowsEmptyQueryResultExceptionWithTheTypeOfTheResult()
    {
        // Arrange
        var queryExecutor = Locator.Resolve<IQueryExecutor>();
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, country_code) VALUES ('1', 'EST');");

        // Act
        var exception = await Assert.ThrowsAsync<EmptyQueryResultException>(async () =>
            await queryExecutor.QuerySingleAsync<UserResult>("select * from users where id = '2'"));

        // Assert
        Assert.Equal(typeof(UserResult), exception.ResultType);
    }

    [Fact]
    public async Task QuerySingle_MoreThanOneResult_ThrowsNonUniqueQueryResultExceptionWithTheTypeOfTheResult()
    {
        // Arrange
        var queryExecutor = Locator.Resolve<IQueryExecutor>();
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, country_code) VALUES ('1', 'EST');");
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, country_code) VALUES ('2', 'EST');");

        // Act
        var exception = await Assert.ThrowsAsync<NonUniqueQueryResultException>(async () =>
            await queryExecutor.QuerySingleAsync<UserResult>("select * from users"));

        // Assert
        Assert.Equal(typeof(UserResult), exception.ResultType);
    }

    [Fact]
    public async Task QuerySingleOrDefault_MoreThanOneResult_ThrowsNonUniqueQueryResultExceptionWithTheTypeOfTheResult()
    {
        // Arrange
        var queryExecutor = Locator.Resolve<IQueryExecutor>();
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, country_code) VALUES ('1', 'EST');");
        await npgsqlClient.ExecuteAsync("INSERT INTO users (id, country_code) VALUES ('2', 'EST');");

        // Act
        var exception = await Assert.ThrowsAsync<NonUniqueQueryResultException>(async () =>
            await queryExecutor.QuerySingleOrDefaultAsync<UserResult>("select * from users", null));

        // Assert
        Assert.Equal(typeof(UserResult), exception.ResultType);
    }
}

public record CountryCode
{
    public string IsoCode { get; }

    public CountryCode(string code)
    {
        Ensure.String.Alpha(code, AlphaOptions.Default)
            .ElseThrowsIllegalArgument("The provided code must only contain alphabetic characters.", nameof(code));
        Ensure.String.Length(code, 3)
            .ElseThrowsIllegalArgument("The provided code must be exactly 3 characters long.", nameof(code));

        IsoCode = code;
    }
}

public record Address
{
    public string Line { get; private set; }
    public string Region { get; private set; }
    public CountryCode CountryCode { get; private set; }

    public Address(string line, string region, CountryCode countryCode)
    {
        Line = line;
        Region = region;
        CountryCode = countryCode;
    }
}

public record UserResult
{
    public required string Id { get; init; }
    public required CountryCode CountryCode { get; init; }
}

public record UserResult2
{
    public required string Id { get; init; }
    public required Address Address { get; init; }
}
