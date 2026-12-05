using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryMaintenanceConcurrencyTests
{
    [Theory]
    [InlineData("recovery")]
    [InlineData("reconciliation")]
    public async Task ConcurrentMaintenance_UpdatesDeliveryOnlyOnce(
        string operation)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var item = await test.SeedAsync(
            configure: (user, registration, delivery) =>
            {
                if (operation == "reconciliation")
                {
                    registration.ExpiresAt = now;
                }
            });

        if (operation == "recovery")
        {
            var claim = await test.CreateService().ClaimNextAsync();

            Assert.NotNull(claim);

            now = claim.LeaseExpiresAt;
        }

        var before = await test.ReloadAsync(item.Id);

        var interceptor =
            new AccountRegistrationDeliveryClaimInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(test.Fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var firstTask = operation == "recovery"
            ? test.CreateRecovery(now, firstDb)
                .RecoverExpiredAsync(timeout.Token)
            : test.CreateReconciliation(now, firstDb)
                .ReconcileAsync(timeout.Token);

        var secondTask = operation == "recovery"
            ? test.CreateRecovery(now, secondDb)
                .RecoverExpiredAsync(timeout.Token)
            : test.CreateReconciliation(now, secondDb)
                .ReconcileAsync(timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, interceptor.Arrivals);
            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);
        }
        finally
        {
            interceptor.Release();

            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, result => result == 1);
        Assert.Single(results, result => result == 0);

        var stored = await test.ReloadAsync(item.Id);

        Assert.NotEqual(
            before.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(before.AttemptCount, stored.AttemptCount);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);

        if (operation == "recovery")
        {
            Assert.Equal(
                AccountRegistrationDeliveryStatus.Pending,
                stored.Status);

            Assert.Equal(now.AddSeconds(30), stored.NextAttemptAt);
            Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        }
        else
        {
            Assert.Equal(
                AccountRegistrationDeliveryStatus.Cancelled,
                stored.Status);

            Assert.Equal(now, stored.CancelledAt);
            Assert.Null(stored.ProtectedToken);
        }

        Assert.Empty(firstDb.ChangeTracker.Entries());
        Assert.Empty(secondDb.ChangeTracker.Entries());

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);
    }
}
