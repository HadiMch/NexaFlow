using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationDeliveryWorkerTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DisabledWorker_StopsWithoutProcessing(
        bool deliveryEnabled,
        bool registrationEnabled)
    {
        var scopes = new RejectingScopeFactory();

        var deliveryOptions =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationDeliveryOptions
                {
                    Enabled = deliveryEnabled
                });

        var registrationOptions =
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = registrationEnabled
                });

        var processor =
            new AccountRegistrationDeliveryBatchProcessor(
                scopes,
                deliveryOptions,
                registrationOptions);

        using var worker =
            new AccountRegistrationDeliveryWorker(
                processor,
                deliveryOptions,
                registrationOptions,
                TimeProvider.System,
                NullLogger<AccountRegistrationDeliveryWorker>.Instance);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await worker.StartAsync(timeout.Token);

        Assert.NotNull(worker.ExecuteTask);

        await worker.ExecuteTask.WaitAsync(timeout.Token);

        Assert.Equal(0, scopes.Calls);

        await worker.StopAsync(timeout.Token);
    }

    private sealed class RejectingScopeFactory : IServiceScopeFactory
    {
        public int Calls { get; private set; }

        public IServiceScope CreateScope()
        {
            Calls++;

            throw new InvalidOperationException(
                "A disabled worker must not create a scope.");
        }
    }
}
