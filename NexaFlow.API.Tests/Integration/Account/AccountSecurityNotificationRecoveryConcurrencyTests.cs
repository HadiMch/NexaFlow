using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationRecoveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationRecoveryConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRecovery_OnlyOneWorkerSucceeds()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1,
            expired: true);

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var firstDb = first.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = second.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.NotSame(firstDb, secondDb);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = test.Fixture.NotificationConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 2);

        var firstTask = CreateService(test, firstDb)
            .RecoverExpiredAsync(timeout.Token);

        var secondTask = CreateService(test, secondDb)
            .RecoverExpiredAsync(timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(2, gate.Arrivals);
            Assert.False(firstTask.IsCompleted);
            Assert.False(secondTask.IsCompleted);
        }
        finally
        {
            interceptor.Disarm();

            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, count => count == 1);
        Assert.Single(results, count => count == 0);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(1, stored.AttemptCount);
        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }

    [Fact]
    public async Task ReclaimedNotification_RejectsPreviousWorker()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);
        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1,
            expired: true);

        var previousLease = item.LeaseId!.Value;

        Assert.Equal(1, await CreateService(test).RecoverExpiredAsync());

        var recovered = await test.ReloadAsync(item.Id);

        var clock = new FixedClock(
            new DateTimeOffset(recovered.NextAttemptAt));

        var options =
            Microsoft.Extensions.Options.Options.Create(test.Settings);

        var claims = new AccountSecurityNotificationClaimService(
            test.Fixture.Db, clock, options);

        var claim = await claims.ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.NotificationId);
        Assert.NotEqual(previousLease, claim.LeaseId);
        Assert.Equal(2, claim.AttemptCount);

        var leases = new AccountSecurityNotificationLeaseService(
            test.Fixture.Db, clock);

        var completion =
            new AccountSecurityNotificationCompletionService(
                test.Fixture.Db, clock, leases);

        var failure =
            new AccountSecurityNotificationFailureService(
                test.Fixture.Db,
                clock,
                leases,
                new AccountSecurityNotificationRetryDelayCalculator(options),
                options);

        var before = await test.ReloadAsync(item.Id);

        Assert.False(await completion.MarkDeliveredAsync(
            item.Id, previousLease));

        Assert.False(await failure.MarkFailedAsync(
            item.Id, previousLease));

        var after = await test.ReloadAsync(item.Id);

        Assert.Equal(before.ConcurrencyStamp, after.ConcurrencyStamp);
        Assert.Equal(claim.LeaseId, after.LeaseId);

        Assert.Equal(
            AccountSecurityNotificationStatus.Processing,
            after.Status);

        Assert.True(await completion.MarkDeliveredAsync(
            item.Id, claim.LeaseId));

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            (await test.ReloadAsync(item.Id)).Status);
    }
}
