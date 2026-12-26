using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryBatchRetentionTests
{
    [Fact]
    public async Task Batch_RemovesExpiredTerminalDelivery()
    {
        await using var test =
            new AccountRegistrationDeliveryBatchTestHelper();

        await test.Preparation.Queue.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var item = await test.Preparation.Queue.SeedAsync(
            configure: (user, registration, delivery) =>
            {
                delivery.Status =
                    AccountRegistrationDeliveryStatus.Cancelled;

                delivery.CancelledAt = now;
                delivery.ProtectedToken = null;
            });

        var cutoff = now.AddDays(
            test.Settings.TerminalRetentionDays);

        await using var provider = test.CreateProvider(cutoff);

        var processor = provider.GetRequiredService<
            AccountRegistrationDeliveryBatchProcessor>();

        Assert.Equal(0, await processor.ProcessBatchAsync());

        Assert.Empty(test.Sender.Messages);

        var db = test.Preparation.Queue.Fixture.Db;

        Assert.False(await db.AccountRegistrationDeliveries
            .AsNoTracking()
            .AnyAsync(value => value.Id == item.Id));

        Assert.True(await db.PendingAccountRegistrations
            .AsNoTracking()
            .AnyAsync(value => value.Id == item.RegistrationId));
    }
}
