using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryBatchIntegrationTests
{
    [Fact]
    public async Task EnabledBatch_ProcessesEligibleDelivery()
    {
        await using var test =
            new AccountRegistrationDeliveryBatchTestHelper();

        var seeded = await test.Preparation.SeedPendingAsync();

        await using var provider = test.CreateProvider();

        var processor = provider.GetRequiredService<
            AccountRegistrationDeliveryBatchProcessor>();

        Assert.Equal(1, await processor.ProcessBatchAsync());

        Assert.Single(test.Sender.Messages);

        var stored = await test.Preparation.Queue
            .ReloadAsync(seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Delivered,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);

        Assert.Equal(0, await processor.ProcessBatchAsync());
        Assert.Single(test.Sender.Messages);
    }

    [Fact]
    public async Task EnabledBatch_RespectsProcessingLimit()
    {
        await using var test =
            new AccountRegistrationDeliveryBatchTestHelper();

        test.Settings.BatchSize = 2;

        var ids = new List<Guid>();

        for (var index = 0; index < 3; index++)
        {
            var seeded = await test.Preparation.SeedPendingAsync(
                ensureIsolation: index == 0);

            ids.Add(seeded.Delivery.Id);
        }

        await using var provider = test.CreateProvider();

        var processor = provider.GetRequiredService<
            AccountRegistrationDeliveryBatchProcessor>();

        Assert.Equal(2, await processor.ProcessBatchAsync());
        Assert.Equal(2, test.Sender.Messages.Count);

        var statuses = new List<AccountRegistrationDeliveryStatus>();

        foreach (var id in ids)
        {
            statuses.Add(
                (await test.Preparation.Queue.ReloadAsync(id))
                    .Status);
        }

        Assert.Equal(2, statuses.Count(status =>
            status == AccountRegistrationDeliveryStatus.Delivered));

        Assert.Single(statuses, status =>
            status == AccountRegistrationDeliveryStatus.Pending);

        Assert.Equal(1, await processor.ProcessBatchAsync());
        Assert.Equal(3, test.Sender.Messages.Count);

        Assert.Equal(0, await processor.ProcessBatchAsync());

        foreach (var id in ids)
        {
            var stored = await test.Preparation.Queue.ReloadAsync(id);

            Assert.Equal(
                AccountRegistrationDeliveryStatus.Delivered,
                stored.Status);

            Assert.Equal(1, stored.AttemptCount);
            Assert.Null(stored.ProtectedToken);
            Assert.Null(stored.LeaseId);
        }
    }

    [Fact]
    public async Task EmptyBatch_ReturnsZero()
    {
        await using var test =
            new AccountRegistrationDeliveryBatchTestHelper();

        await test.Preparation.Queue.EnsureQueueIsolatedAsync();

        await using var provider = test.CreateProvider();

        var processor = provider.GetRequiredService<
            AccountRegistrationDeliveryBatchProcessor>();

        Assert.Equal(0, await processor.ProcessBatchAsync());

        Assert.Empty(test.Sender.Messages);
    }
}
