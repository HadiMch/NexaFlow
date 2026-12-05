using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationDeliveryWorkerLifecycleTests
{
    [Fact]
    public async Task EnabledWorker_AttemptsProcessing()
    {
        var factory = new ObservedScopeFactory();

        using var worker = CreateWorker(factory);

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
                new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await worker.StopAsync(timeout.Token);
        }
    }

    [Fact]
    public async Task FailedBatch_DoesNotTerminateWorker()
    {
        var factory = new ObservedScopeFactory();

        using var worker = CreateWorker(factory);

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
                new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await worker.StopAsync(timeout.Token);
        }
    }

    [Fact]
    public async Task StopAsync_TerminatesPolling()
    {
        var factory = new ObservedScopeFactory();

        using var worker = CreateWorker(
            factory, pollingInterval: 300);

        try
        {
            await worker.StartAsync(CancellationToken.None);

            await factory.FirstAttempt.Task.WaitAsync(
                TimeSpan.FromSeconds(5));
        }
        finally
        {
            using var timeout =
                new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await worker.StopAsync(timeout.Token);
        }

        Assert.NotNull(worker.ExecuteTask);

        await worker.ExecuteTask.WaitAsync(
            TimeSpan.FromSeconds(5));

        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
        Assert.Equal(1, factory.Calls);
    }

    private static AccountRegistrationDeliveryWorker CreateWorker(
        IServiceScopeFactory factory,
        int pollingInterval = 1)
    {
        var deliveryOptions =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = true,
                    PollingIntervalSeconds = pollingInterval
                });

        var registrationOptions =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = true
                });

        return new AccountRegistrationDeliveryWorker(
            new AccountRegistrationDeliveryBatchProcessor(
                factory,
                deliveryOptions,
                registrationOptions),
            deliveryOptions,
            registrationOptions,
            TimeProvider.System,
            NullLogger<AccountRegistrationDeliveryWorker>.Instance);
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
                "Simulated registration batch infrastructure failure.");
        }
    }
}
