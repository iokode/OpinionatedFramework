using System;
using System.Net.Http;
using System.Threading.Tasks;
using FluentNHibernate.Cfg;
using FluentNHibernate.Cfg.Db;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Json;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.Middlewares;
using IOKode.OpinionatedFramework.AspNetCoreIntegrations.OpenApi;
using IOKode.OpinionatedFramework.ServiceContainer;
using IOKode.OpinionatedFramework.ContractImplementations.CommandExecutor;
using IOKode.OpinionatedFramework.ContractImplementations.NHibernate.Postgres;
using IOKode.OpinionatedFramework.Logging;
using IOKode.OpinionatedFramework.Operations.Exceptions.Refusals;
using IOKode.OpinionatedFramework.Resources.Middlewares;
using IOKode.OpinionatedFramework.TestHelpers;
using IOKode.OpinionatedFramework.TestHelpers.Containers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;
using Xunit.Abstractions;

namespace IOKode.OpinionatedFramework.Tests.ResourceControllers.Config;

public class ResourceControllersFixture : IAsyncLifetime
{
    public required HttpClient Client { get; set; }

    /// <summary>
    /// A client of a host that does not answer 400 by itself when the model state is invalid
    /// (<see cref="ApiBehaviorOptions.SuppressModelStateInvalidFilter"/>), so the actions run with it invalid.
    /// </summary>
    public required HttpClient ClientWithoutModelStateInvalidFilter { get; set; }

    /// <summary>
    /// A client of a host that answers a refusal because whoever asked may not do it with <c>404</c>, has no way to build
    /// the type of a refusal with a code configured, and customizes every problem document with the extension
    /// <c>customized</c>.
    /// </summary>
    public required HttpClient ClientWithOtherRefusalOptions { get; set; }

    public Func<ITestOutputHelper> TestOutputHelperFactory { get; set; } = null!;
    public readonly PostgresContainer PostgresContainer = new();

    public async Task InitializeAsync()
    {
        await PostgresContainer.InitializeAsync();
        string connectionString = PostgresHelper.ConnectionString;
        Container.Services.AddTransient<ILogging>(_ => new XUnitLogging(TestOutputHelperFactory()));
        Container.Services.AddDefaultCommandExecutor(options =>
        {
            options.AddMiddleware<ResourceNotFoundCommandMiddleware>();
        });
        Container.Services.AddNHibernateWithPostgres(options =>
        {
            Fluently.Configure(options)
                .Database(PostgreSQLConfiguration.PostgreSQL83
                    .ConnectionString(connectionString))
                .BuildConfiguration();
        }, options =>
        {
           options.AddMiddleware<ResourceNotFoundQueryMiddleware>();
           options.AddMiddleware<TenantQueryMiddleware>();
        });
        Container.Services.AddControllers(options =>
        {
            options.Filters.Add(new ProducesAttribute("application/json"));
        }).AddApplicationPart(typeof(ResourceControllersFixture).Assembly);

        Container.Services.AddOpenApi("v1");
        Client = await StartHostAsync(suppressModelStateInvalidFilter: false, ConfigureProblemType);
        ClientWithoutModelStateInvalidFilter = await StartHostAsync(suppressModelStateInvalidFilter: true, ConfigureProblemType);
        ClientWithOtherRefusalOptions = await StartHostAsync(suppressModelStateInvalidFilter: false,
            options => options.NotAllowedStatusCode = StatusCodes.Status404NotFound,
            options => options.CustomizeProblemDetails = context => context.ProblemDetails.Extensions["customized"] = true);

        Container.Initialize();
    }

    /// <summary>
    /// Builds the type of a refusal by state under a path of its own, and the type of any other refusal as a URN.
    /// </summary>
    private static void ConfigureProblemType(OperationRefusedOptions options)
    {
        options.ProblemType = refusal => refusal is RefusedByStateException
            ? $"https://docs.example.com/conflicts/{refusal.Code}"
            : $"urn:example:problem:{refusal.Code}";
    }

    private static async Task<HttpClient> StartHostAsync(bool suppressModelStateInvalidFilter,
        Action<OperationRefusedOptions> configureRefusals, Action<ProblemDetailsOptions>? configureProblemDetails = null)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddControllers(options =>
                        {
                            options.Filters.Add(new ProducesAttribute("application/json"));
                            options.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), StatusCodes.Status500InternalServerError));
                            options.Filters.Add(new ProducesResponseTypeAttribute(StatusCodes.Status404NotFound));
                            options.Conventions.Add(new PublicGroupRouteConvention());
                        })
                        .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new UpdatableJsonConverter()))
                        .AddApplicationPart(typeof(ResourceControllersFixture).Assembly);
                        services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = suppressModelStateInvalidFilter);
                        services.AddProblemDetails(configureProblemDetails);
                        services.Configure(configureRefusals);
                        services.AddTransient<OperationRefusedControllerMiddleware>();
                        services.AddTransient<UnhandledExceptionControllerMiddleware>();
                        services.AddOpenApi("v1", options =>
                        {
                            options.AddSchemaTransformer<UpdatableSchemaTransformer>();
                        });
                    })
                    .Configure(app =>
                    {
                        app.UseMiddleware<UnhandledExceptionControllerMiddleware>();
                        app.UseMiddleware<OperationRefusedControllerMiddleware>();
                        app.UseRouting();
                        app.UseEndpoints(endpoints =>
                        {
                            endpoints.MapControllers();
                            endpoints.MapOpenApi();
                        });
                    });
            })
            .StartAsync();

        return host.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        ClientWithoutModelStateInvalidFilter.Dispose();
        ClientWithOtherRefusalOptions.Dispose();
        await PostgresContainer.DisposeAsync();
    }
}
