using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryProcessorFinalizationTests
{
    [Fact]
    public async Task CancellationAfterSuccessfulSend_StillCompletesDelivery()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync();

        using var cancellation = new CancellationTokenSource();

        var sender = new AccountRegistrationDeliveryControlledSender(
            (message, ct) =>
            {
                cancellation.Cancel();

                return Task.CompletedTask;
            });

        var result = await test.CreateProcessor(sender)
            .ProcessNextAsync(cancellation.Token);

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.Delivered,
            result);

        Assert.Equal(1, sender.Attempts);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Delivered,
            stored.Status);

        Assert.NotNull(stored.DeliveredAt);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }

    [Fact]
    public async Task LeaseLostAfterSend_CannotOverwriteNewState()
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedPendingAsync();

        var sender = new AccountRegistrationDeliveryControlledSender(
            async (message, ct) =>
            {
                using var scope =
                    test.Queue.Fixture.CreateIndependentScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var processing = await db.AccountRegistrationDeliveries
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.Id == seeded.Delivery.Id, ct);

                var recovered = await test.Queue.CreateRecovery(
                        processing.LeaseExpiresAt!.Value, db)
                    .RecoverExpiredAsync(ct);

                Assert.Equal(1, recovered);
            });

        var result = await test.CreateProcessor(sender)
            .ProcessNextAsync();

        Assert.Equal(
            AccountRegistrationDeliveryProcessingResult.LeaseLost,
            result);

        Assert.Equal(1, sender.Attempts);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);

        Assert.Equal(
            seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.DeliveredAt);
    }
}
