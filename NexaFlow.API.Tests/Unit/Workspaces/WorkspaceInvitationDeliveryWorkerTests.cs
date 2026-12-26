using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationDeliveryWorkerTests
{
    [Fact]
    public async Task DisabledWorker_DoesNotCreateScopes()
    {
        var factory = new ObservedScopeFactory();

        using var worker = CreateWorker(
            factory, enabled: false);

        await worker.StartAsync(CancellationToken.None);

        Assert.NotNull(worker.ExecuteTask);

        await worker.ExecuteTask.WaitAsync(
            TimeSpan.FromSeconds(5));

        Assert.Equal(0, factory.Calls);

        await worker.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task EnabledWorker_AttemptsProcessing()
    {
        var factory = new ObservedScopeFactory();

        using var worker = CreateWorker(
            factory, enabled: true);

        try
        {
            await worker.StartAsync(CancellationToken.None);

            await factory.FirstAttempt.Task.WaitAsync(
                TimeSpan.FromSeconds(5));

            Assert.True(factory.Calls >= 1);
            Assert.NotNull(worker.ExecuteTask);
            Assert.False(worker.ExecuteTask.IsCompleted);
        }
        finally
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5));

            await worker.StopAsync(timeout.Token);
        }
    }

    [Fact]
    public async Task FailedBatch_DoesNotTerminateWorker()
    {
        var factory = new ObservedScopeFactory();

        using var worker = CreateWorker(
            factory, enabled: true);

        try
        {
            await worker.StartAsync(CancellationToken.None);

            await factory.SecondAttempt.Task.WaitAsync(
                TimeSpan.FromSeconds(10));

            Assert.True(factory.Calls >= 2);
            Assert.NotNull(worker.ExecuteTask);
            Assert.False(worker.ExecuteTask.IsCompleted);
        }
        finally
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5));

            await worker.StopAsync(timeout.Token);
        }
    }

    [Fact]
    public async Task StopAsync_TerminatesPolling()
    {
        var factory = new ObservedScopeFactory();

        using var worker = CreateWorker(
            factory, enabled: true,
            pollingInterval: 300);

        await worker.StartAsync(CancellationToken.None);

        try
        {
            await factory.FirstAttempt.Task.WaitAsync(
                TimeSpan.FromSeconds(5));
        }
        finally
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5));

            await worker.StopAsync(timeout.Token);
        }

        Assert.NotNull(worker.ExecuteTask);

        await worker.ExecuteTask.WaitAsync(
            TimeSpan.FromSeconds(5));

        Assert.True(worker.ExecuteTask.IsCompleted);
        Assert.Equal(1, factory.Calls);
    }

    private static WorkspaceInvitationDeliveryWorker CreateWorker(
        IServiceScopeFactory factory,
        bool enabled,
        int pollingInterval = 1)
    {
        var options =
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    Enabled = enabled,
                    PollingIntervalSeconds = pollingInterval
                });

        return new(
            factory,
            options,
            TimeProvider.System,
            NullLogger<WorkspaceInvitationDeliveryWorker>.Instance);
    }

    private sealed class ObservedScopeFactory : IServiceScopeFactory
    {
        private int calls;

        public int Calls => Volatile.Read(ref calls);

        public TaskCompletionSource FirstAttempt { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource SecondAttempt { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IServiceScope CreateScope()
        {
            var count = Interlocked.Increment(ref calls);

            FirstAttempt.TrySetResult();

            if (count >= 2)
            {
                SecondAttempt.TrySetResult();
            }

            throw new InvalidOperationException(
                "Simulated batch infrastructure failure.");
        }
    }
}
