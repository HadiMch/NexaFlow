using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryProcessorCancellationTests
{
    [Fact]
    public async Task CancellationBeforeClaim_LeavesDeliveryUnchanged()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync();

        var sender = new TestEmailSender();

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            test.CreateProcessor(sender)
                .ProcessNextAsync(cancellation.Token));

        Assert.Empty(sender.Messages);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(0, stored.AttemptCount);

        Assert.Equal(
            seeded.Delivery.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(
            seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);

        Assert.Null(stored.LeaseId);
    }

    [Fact]
    public async Task CancellationDuringSend_LeavesLeaseForRecovery()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync();

        using var cancellation = new CancellationTokenSource();

        var sender = new AccountRegistrationDeliveryControlledSender(
            (message, ct) =>
            {
                cancellation.Cancel();

                ct.ThrowIfCancellationRequested();

                return Task.CompletedTask;
            });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            test.CreateProcessor(sender)
                .ProcessNextAsync(cancellation.Token));

        Assert.Equal(1, sender.Attempts);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Processing,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotNull(stored.LeaseId);
        Assert.NotNull(stored.LeaseExpiresAt);

        Assert.Equal(
            seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);

        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);

        Assert.Equal(1, await test.Queue
            .CreateRecovery(stored.LeaseExpiresAt!.Value)
            .RecoverExpiredAsync());

        var recovered = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            recovered.Status);

        Assert.Null(recovered.LeaseId);

        var retrySender = new TestEmailSender();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.Delivered,
            await test.CreateProcessor(
                    retrySender, recovered.NextAttemptAt)
                .ProcessNextAsync());

        Assert.Single(retrySender.Messages);
    }
}
