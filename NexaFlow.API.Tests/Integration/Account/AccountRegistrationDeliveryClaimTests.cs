using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimTests
{
    [Fact]
    public async Task DueDelivery_IsClaimedAndPersisted()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.DeliveryId);
        Assert.Equal(item.RegistrationId, claim.RegistrationId);
        Assert.NotEqual(Guid.Empty, claim.LeaseId);
        Assert.Equal(1, claim.AttemptCount);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Processing,
            stored.Status);

        Assert.Equal(claim.LeaseId, stored.LeaseId);
        Assert.Equal(claim.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(1, stored.AttemptCount);

        Assert.Equal(
            AccountRegistrationDeliveryClaimTestHelper.Now,
            stored.LastAttemptAt);

        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);

        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Fact]
    public async Task EmptyQueue_ReturnsNull()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Fact]
    public async Task Claim_UsesConfiguredLeaseDuration()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        test.Settings.LeaseDurationSeconds = 90;

        var item = await test.SeedAsync();
        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.DeliveryId);

        Assert.Equal(
            AccountRegistrationDeliveryClaimTestHelper.Now.AddSeconds(90),
            claim.LeaseExpiresAt);

        Assert.Equal(
            claim.LeaseExpiresAt,
            (await test.ReloadAsync(item.Id)).LeaseExpiresAt);
    }

    [Fact]
    public async Task ClaimService_IsRegisteredAsScoped()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<AccountRegistrationDeliveryClaimService>();

        Assert.Same(service, first.ServiceProvider
            .GetRequiredService<AccountRegistrationDeliveryClaimService>());

        Assert.NotSame(service, second.ServiceProvider
            .GetRequiredService<AccountRegistrationDeliveryClaimService>());
    }
}
