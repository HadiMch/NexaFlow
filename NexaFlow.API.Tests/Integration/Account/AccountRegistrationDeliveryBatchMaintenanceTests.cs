using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryBatchMaintenanceTests
{
    [Fact]
    public async Task Batch_ReconcilesExpiredRegistrationWithoutSending()
    {
        await using var test =
            new AccountRegistrationDeliveryBatchTestHelper();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var seeded = await test.Preparation.SeedPendingAsync(
            (registration, delivery, token) =>
                registration.ExpiresAt = now);

        await using var provider = test.CreateProvider();

        var processor = provider.GetRequiredService<
            AccountRegistrationDeliveryBatchProcessor>();

        Assert.Equal(0, await processor.ProcessBatchAsync());

        Assert.Empty(test.Sender.Messages);

        var stored = await test.Preparation.Queue
            .ReloadAsync(seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Cancelled,
            stored.Status);

        Assert.Equal(now, stored.CancelledAt);
        Assert.Equal(0, stored.AttemptCount);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
    }

    [Fact]
    public async Task Batch_RecoversExpiredLeaseBeforeProcessing()
    {
        await using var test =
            new AccountRegistrationDeliveryBatchTestHelper();

        var seeded = await test.Preparation.SeedAndClaimAsync();

        var now = seeded.Claim.LeaseExpiresAt;

        await using var provider = test.CreateProvider(now);

        var processor = provider.GetRequiredService<
            AccountRegistrationDeliveryBatchProcessor>();

        Assert.Equal(0, await processor.ProcessBatchAsync());

        Assert.Empty(test.Sender.Messages);

        var stored = await test.Preparation.Queue
            .ReloadAsync(seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(now.AddSeconds(30), stored.NextAttemptAt);
        Assert.Equal(1, stored.AttemptCount);

        Assert.Equal(
            seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }
}
