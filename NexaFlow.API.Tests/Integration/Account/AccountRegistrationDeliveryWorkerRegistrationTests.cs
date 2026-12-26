using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryWorkerRegistrationTests
{
    [Fact]
    public async Task Worker_IsRegisteredExactlyOnce()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        using var scope = test.Fixture.CreateIndependentScope();

        var workers = scope.ServiceProvider
            .GetServices<IHostedService>()
            .OfType<AccountRegistrationDeliveryWorker>();

        Assert.Single(workers);
    }

    [Fact]
    public async Task BatchProcessor_IsSingleton()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        Assert.Same(
            first.ServiceProvider.GetRequiredService<
                AccountRegistrationDeliveryBatchProcessor>(),
            second.ServiceProvider.GetRequiredService<
                AccountRegistrationDeliveryBatchProcessor>());
    }

    [Fact]
    public async Task RetentionService_IsScoped()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<
                AccountRegistrationDeliveryRetentionService>();

        Assert.Same(service,
            first.ServiceProvider.GetRequiredService<
                AccountRegistrationDeliveryRetentionService>());

        Assert.NotSame(service,
            second.ServiceProvider.GetRequiredService<
                AccountRegistrationDeliveryRetentionService>());
    }

    [Fact]
    public async Task RegistrationDelivery_IsDisabledInTestHost()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        using var scope = test.Fixture.CreateIndependentScope();

        var registration = scope.ServiceProvider
            .GetRequiredService<IOptions<AccountRegistrationOptions>>();

        var delivery = scope.ServiceProvider
            .GetRequiredService<IOptions<AccountRegistrationDeliveryOptions>>();

        Assert.False(registration.Value.Enabled);
        Assert.False(delivery.Value.Enabled);
    }
}
