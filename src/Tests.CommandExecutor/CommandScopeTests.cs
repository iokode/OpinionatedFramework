using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IOKode.OpinionatedFramework.ServiceContainer;
using IOKode.OpinionatedFramework.ServiceLocation;
using IOKode.OpinionatedFramework.Operations.Commands;
using IOKode.OpinionatedFramework.Operations.Commands.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IOKode.OpinionatedFramework.Tests.CommandExecutor;

public class CommandScopeTests
{
    [Fact]
    public async Task InvokeCommandMaintainsScopeInDeep_Success()
    {
        // Arrange
        var executor = Helpers.CreateExecutorWithSampleScopedService(_ => { });

        // Act
        var cmd = new InDeepCommand();
        var servicesFromFirstExecution = await executor.InvokeAsync<InDeepCommand, (SampleService, SampleService)>(cmd, CancellationToken.None);
        var servicesFromSecondExecution = await executor.InvokeAsync<InDeepCommand, (SampleService, SampleService)>(cmd, CancellationToken.None);
        
        // Assert
        Assert.Same(servicesFromFirstExecution.Item1, servicesFromFirstExecution.Item2);
        Assert.Same(servicesFromSecondExecution.Item1, servicesFromSecondExecution.Item2);
        Assert.NotSame(servicesFromFirstExecution.Item1, servicesFromSecondExecution.Item1);
    }
    
    [Fact]
    public async Task InvokesCommandWithScopedService_SameServiceIsResolved()
    {
        // Arrange
        var executor = Helpers.CreateExecutorWithSampleScopedService(_ => { });

        // Act
        var cmd = new SampleCommand();
        var servicesFromFirstExecution = await executor.InvokeAsync<SampleCommand, (SampleService, SampleService)>(cmd, CancellationToken.None);
        var servicesFromSecondExecution = await executor.InvokeAsync<SampleCommand, (SampleService, SampleService)>(cmd, CancellationToken.None);

        // Assert
        Assert.Same(servicesFromFirstExecution.Item1, servicesFromFirstExecution.Item2);
        Assert.Same(servicesFromSecondExecution.Item1, servicesFromSecondExecution.Item2);
        Assert.NotSame(servicesFromFirstExecution.Item1, servicesFromSecondExecution.Item1);
    }

    [Fact]
    public async Task InvokeCommandAsync_DoesNotOverrideServiceScopes()
    {
        // Arrange
        var executor = Helpers.CreateExecutor(() =>
        {
            Container.Services.AddScoped<ScopedStateService>();
        }, _ => { });

        var cmd = new SampleCommandWithScopedState();
        var tasks = new List<Task<string>>();

        // Act
        for (int i = 0; i < 1000; i++)
        {
            // Run 1000 cmds concurrently
            tasks.Add(Task.Run(async () => await executor.InvokeAsync<SampleCommandWithScopedState, string>(cmd, CancellationToken.None)));
        }

        var results = await Task.WhenAll(tasks);

        // Assert
        // Check that each cmd got its own unique scoped state
        Assert.Equal(1000, results.Length); // 100 cmds
        Assert.Equal(1000, results.Distinct().Count()); // Each scoped state should be unique
    }

    [Fact]
    public async Task InvokeCommandAsync_EnsureScopedServiceProviderDoesNotRemains()
    {
        // Arrange
        var executor = Helpers.CreateExecutorWithSampleScopedService(_ => { });

        // Act
        var cmd = new GetProviderCommand();
        var provider = await executor.InvokeAsync<GetProviderCommand, IServiceProvider>(cmd, CancellationToken.None);

        // Arrange
        Assert.NotSame(Container.Services, provider);
        Assert.NotSame(provider, Locator.ServiceProvider);
    }

    [Fact]
    public async Task InvokeCommandWithMiddleware_ScopeIsShared()
    {
        // Arrange
        var executor = Helpers.CreateExecutorWithSampleScopedService(option =>
        {
            option.AddMiddleware<SetSampleServiceInSharedDataMiddleware>();
        });
        
        // Act & Assert (assertions inside command)
        var cmd = new AssertSharedDateServiceIsSameCommand();
        await executor.InvokeAsync(cmd, CancellationToken.None);
    }
    
    [Fact]
    public async Task InvokeCommandInsideCommand_ScopeIsReused()
    {
        // Arrange
        var executor = Helpers.CreateRegisteredExecutorWithSampleScopedService(_ => { });

        // Act
        var cmd = new OuterCommand();
        var (outerService, innerService) = await executor.InvokeAsync<OuterCommand, (SampleService, SampleService)>(cmd, CancellationToken.None);

        // Assert
        Assert.Same(outerService, innerService);
    }

    [Fact]
    public async Task InvokeCommandInsideCommand_OuterScopeSurvivesTheInnerCommand()
    {
        // Arrange
        var executor = Helpers.CreateRegisteredExecutorWithSampleScopedService(_ => { });

        // Act
        var cmd = new ResolveAfterInnerCommand();
        var (beforeInner, afterInner) = await executor.InvokeAsync<ResolveAfterInnerCommand, (SampleService, SampleService)>(cmd, CancellationToken.None);

        // Assert
        Assert.Same(beforeInner, afterInner);
    }

    [Fact]
    public async Task IndependentScopeInsideCommand_DoesNotShareNorStealTheCommandScope()
    {
        // Arrange
        var executor = Helpers.CreateExecutorWithSampleScopedService(_ => { });

        // Act
        var cmd = new IndependentScopeCommand();
        var (commandService, independentService, afterIndependentService) =
            await executor.InvokeAsync<IndependentScopeCommand, (SampleService, SampleService, SampleService)>(cmd, CancellationToken.None);

        // Assert
        Assert.NotSame(commandService, independentService);
        Assert.Same(commandService, afterIndependentService);
    }

    private class OuterCommand : Command<(SampleService, SampleService)>
    {
        protected override async Task<(SampleService, SampleService)> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var outerService = Locator.Resolve<SampleService>();
            var innerService = await new InnerCommand().InvokeAsync(executionContext.CancellationToken);

            return (outerService, innerService);
        }
    }

    private class ResolveAfterInnerCommand : Command<(SampleService, SampleService)>
    {
        protected override async Task<(SampleService, SampleService)> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var beforeInner = Locator.Resolve<SampleService>();
            await new InnerCommand().InvokeAsync(executionContext.CancellationToken);

            return (beforeInner, Locator.Resolve<SampleService>());
        }
    }

    private class InnerCommand : Command<SampleService>
    {
        protected override Task<SampleService> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            return Task.FromResult(Locator.Resolve<SampleService>());
        }
    }

    private class IndependentScopeCommand : Command<(SampleService, SampleService, SampleService)>
    {
        protected override async Task<(SampleService, SampleService, SampleService)> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var commandService = Locator.Resolve<SampleService>();

            SampleService independentService;
            await using (var scope = Container.Advanced.CreateIndependentScope())
            {
                independentService = Locator.Resolve<SampleService>();
                Assert.Same(independentService, scope.ServiceProvider.GetRequiredService<SampleService>());
            }

            return (commandService, independentService, Locator.Resolve<SampleService>());
        }
    }

    private class SetSampleServiceInSharedDataMiddleware : CommandMiddleware
    {
        public override Task ExecuteAsync(ICommandExecutionContext executionContext, InvokeNextMiddlewareDelegate nextAsync)
        {
            executionContext.SharedData.Set("Service", Locator.Resolve<SampleService>());
            return Task.CompletedTask;
        }
    }

    private class AssertSharedDateServiceIsSameCommand : Command
    {
        protected override Task ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var serviceFromSharedData = executionContext.SharedData.GetOrDefault("Service");
            var serviceFromLocator = Locator.Resolve<SampleService>();
            
            Assert.Same(serviceFromLocator, serviceFromSharedData);
            
            return Task.CompletedTask;
        }
    }

    private class SampleCommand : Command<(SampleService, SampleService)>
    {
        protected override Task<(SampleService, SampleService)> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var service = Locator.Resolve<SampleService>();
            var service2 = Locator.Resolve<SampleService>();

            return Task.FromResult((service, service2));
        }
    }

    private class GetProviderCommand : Command<IServiceProvider>
    {
        protected override Task<IServiceProvider> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            return Task.FromResult(Locator.ServiceProvider!);
        }
    }

    private class ScopedStateService
    {
        public string State { get; set; }

        public ScopedStateService()
        {
            State = Guid.NewGuid().ToString();
        }
    }

    private class SampleCommandWithScopedState : Command<string>
    {
        protected override async Task<string> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var scopedStateService = Locator.Resolve<ScopedStateService>();
            var scopedStateToModify = Locator.Resolve<ScopedStateService>();

            scopedStateToModify.State += "-modified";

            int delay = new Random().Next(1000, 4000);
            await Task.Delay(delay);

            return scopedStateService.State;
        }
    }

    private class InDeepCommand : Command<(SampleService, SampleService)>
    {
        public class InnerSyncClass
        {
            public SampleService Method()
            {
                return Locator.Resolve<SampleService>();
            }
        }

        public class InnerAsyncClass
        {
            public async Task<SampleService> Method()
            {
                var service = Locator.Resolve<SampleService>();
                await Task.Delay(1000);
                return service;
            }
        }

        protected override async Task<(SampleService, SampleService)> ExecuteAsync(ICommandExecutionContext executionContext)
        {
            var sync = new InnerSyncClass();
            var async = new InnerAsyncClass();
            var item1 = sync.Method();
            var item2 = await async.Method();

            return (item1, item2);
        }
    }
}
