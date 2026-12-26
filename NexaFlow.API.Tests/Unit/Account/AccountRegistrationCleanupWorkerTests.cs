using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationCleanupWorkerTests
{
    [Fact]
    public void AutomaticCleanup_IsDisabledByDefault()
    {
        var options = new AccountRegistrationOptions();

        Assert.False(options.Enabled);
        Assert.False(options.CleanupEnabled);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public async Task DisabledWorker_DoesNotCreateDatabaseScope(
        bool registrationEnabled,
        bool cleanupEnabled,
        bool deliveryEnabled)
    {
        var scopes = new FailingScopeFactory();

        using var worker = CreateWorker(
            scopes,
            registrationEnabled,
            cleanupEnabled,
            deliveryEnabled);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await worker.StartAsync(timeout.Token);

        Assert.NotNull(worker.ExecuteTask);

        await worker.ExecuteTask.WaitAsync(timeout.Token);

        Assert.Equal(0, scopes.Calls);

        await worker.StopAsync(timeout.Token);
    }

    [Fact]
    public async Task EnabledWorker_HandlesFailureAndStopsGracefully()
    {
        var scopes = new FailingScopeFactory();

        using var worker = CreateWorker(
            scopes, true, true, true);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await worker.StartAsync(timeout.Token);

        await scopes.Entered.Task.WaitAsync(timeout.Token);

        Assert.Equal(1, scopes.Calls);

        Assert.NotNull(worker.ExecuteTask);
        Assert.False(worker.ExecuteTask.IsFaulted);

        await worker.StopAsync(timeout.Token);

        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
        Assert.Equal(1, scopes.Calls);
    }

    private static AccountRegistrationCleanupWorker CreateWorker(
        IServiceScopeFactory scopes,
        bool registrationEnabled,
        bool cleanupEnabled,
        bool deliveryEnabled)
    {
        return new AccountRegistrationCleanupWorker(
            scopes,
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = registrationEnabled,
                    CleanupEnabled = cleanupEnabled
                }),
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = deliveryEnabled
                }),
            TimeProvider.System,
            NullLogger<AccountRegistrationCleanupWorker>.Instance);
    }

    private sealed class FailingScopeFactory : IServiceScopeFactory
    {
        private int calls;

        public int Calls => Volatile.Read(ref calls);

        public TaskCompletionSource Entered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IServiceScope CreateScope()
        {
            Interlocked.Increment(ref calls);

            Entered.TrySetResult();

            throw new InvalidOperationException(
                "Synthetic cleanup scope failure.");
        }
    }
}
