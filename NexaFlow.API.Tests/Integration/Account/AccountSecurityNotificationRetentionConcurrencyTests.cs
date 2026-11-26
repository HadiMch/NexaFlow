using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationRetentionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationRetentionConcurrencyTests
{
    [Fact]
    public async Task ConcurrentCleanup_DeletesNotificationOnlyOnce()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(
            test, AccountSecurityNotificationStatus.Delivered, 40);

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

        var firstTask = CreateCleanup(test, firstDb)
            .DeleteExpiredAsync(timeout.Token);

        var secondTask = CreateCleanup(test, secondDb)
            .DeleteExpiredAsync(timeout.Token);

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

        Assert.Single(results, result => result == 1);
        Assert.Single(results, result => result == 0);

        Assert.False(await ExistsAsync(test, item.Id));
    }

    [Fact]
    public async Task ModifiedCandidate_IsNotDeletedUsingStaleStamp()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(
            test, AccountSecurityNotificationStatus.Failed, 40);

        using var scope = test.Fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var replacementStamp = Guid.NewGuid();

        var interceptor = test.Fixture.NotificationConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 1);

        var cleanupTask = CreateCleanup(test, db)
            .DeleteExpiredAsync(timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(1, gate.Arrivals);
            Assert.False(cleanupTask.IsCompleted);

            var affected = await test.Fixture.Db
                .AccountSecurityNotifications
                .Where(n => n.Id == item.Id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        n => n.ConcurrencyStamp,
                        replacementStamp),
                    timeout.Token);

            Assert.Equal(1, affected);
        }
        finally
        {
            interceptor.Disarm();

            await cleanupTask;
        }

        Assert.Equal(0, await cleanupTask);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(replacementStamp, stored.ConcurrencyStamp);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            stored.Status);
    }

    private static AccountSecurityNotificationRetentionService
        CreateCleanup(
            AccountSecurityNotificationClaimTestHelper test,
            AppDbContext db)
    {
        return new(
            db,
            new FixedClock(new DateTimeOffset(
                AccountSecurityNotificationClaimTestHelper.Now)),
            Microsoft.Extensions.Options.Options.Create(test.Settings));
    }

    private sealed class FixedClock(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
