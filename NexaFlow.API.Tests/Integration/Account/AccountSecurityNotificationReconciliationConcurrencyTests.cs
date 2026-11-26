using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationReconciliationConcurrencyTests
{
    [Fact]
    public async Task ConcurrentReconciliation_OnlyOneWorkerSucceeds()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await AccountSecurityNotificationReconciliationTests
            .EnsureIsolatedAsync(test);

        var item = await test.SeedAsync(
            attempts: test.Settings.MaxAttempts);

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
            .ReconcileAsync(timeout.Token);

        var secondTask = CreateService(test, secondDb)
            .ReconcileAsync(timeout.Token);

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

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            stored.Status);

        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.NotNull(stored.FailedAt);
        Assert.Null(stored.LeaseId);
    }

    [Fact]
    public async Task StaleCandidate_CannotOverwriteNewerState()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await AccountSecurityNotificationReconciliationTests
            .EnsureIsolatedAsync(test);

        var item = await test.SeedAsync(
            attempts: test.Settings.MaxAttempts);

        using var scope = test.Fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var replacementStamp = Guid.NewGuid();

        var interceptor = test.Fixture.NotificationConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 1);

        var reconciliationTask = CreateService(test, db)
            .ReconcileAsync(timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(1, gate.Arrivals);
            Assert.False(reconciliationTask.IsCompleted);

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

            await reconciliationTask;
        }

        Assert.Equal(0, await reconciliationTask);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(replacementStamp, stored.ConcurrencyStamp);
        Assert.Null(stored.FailedAt);
        Assert.Equal(item.AttemptCount, stored.AttemptCount);
    }

    private static AccountSecurityNotificationReconciliationService
        CreateService(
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
