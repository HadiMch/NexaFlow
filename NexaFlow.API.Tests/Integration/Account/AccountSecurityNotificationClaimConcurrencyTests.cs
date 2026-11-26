using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationClaimConcurrencyTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ConcurrentWorkers_ClaimEachNotificationOnlyOnce(
        int notificationCount)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var items = new List<AccountSecurityNotification>();

        for (var i = 0; i < notificationCount; i++)
        {
            items.Add(await test.SeedAsync(dueOffset: -10 + i));
        }

        using var firstScope =
            test.Fixture.CreateIndependentScope();

        using var secondScope =
            test.Fixture.CreateIndependentScope();

        var firstDb = firstScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = secondScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.NotSame(firstDb, secondDb);

        var firstService = test.CreateService(firstDb);
        var secondService = test.CreateService(secondDb);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = test.Fixture.NotificationConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 2);

        var firstTask = firstService.ClaimNextAsync(timeout.Token);
        var secondTask = secondService.ClaimNextAsync(timeout.Token);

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

        var claims = results
            .OfType<AccountSecurityNotificationClaim>()
            .ToArray();

        Assert.Equal(notificationCount, claims.Length);

        Assert.Equal(
            notificationCount,
            claims.Select(claim => claim.NotificationId)
                .Distinct().Count());

        Assert.Equal(
            notificationCount,
            claims.Select(claim => claim.LeaseId)
                .Distinct().Count());

        Assert.Equal(
            2 - notificationCount,
            results.Count(result => result is null));

        foreach (var item in items)
        {
            var claim = Assert.Single(
                claims,
                result => result.NotificationId == item.Id);

            var stored = await test.ReloadAsync(item.Id);

            Assert.Equal(
                AccountSecurityNotificationStatus.Processing,
                stored.Status);

            Assert.Equal(1, stored.AttemptCount);
            Assert.Equal(1, claim.AttemptCount);
            Assert.Equal(claim.LeaseId, stored.LeaseId);
            Assert.Equal(claim.LeaseExpiresAt, stored.LeaseExpiresAt);

            Assert.NotEqual(Guid.Empty, claim.LeaseId);
            Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);

            Assert.Null(stored.DeliveredAt);
            Assert.Null(stored.FailedAt);
        }

        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);

        Assert.Empty(firstDb.ChangeTracker.Entries());
        Assert.Empty(secondDb.ChangeTracker.Entries());

        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Fact]
    public async Task CancellationBeforeUpdate_LeavesNotificationUnchanged()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        using var scope = test.Fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        using var cancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                timeout.Token);

        var interceptor = test.Fixture.NotificationConcurrency;
        var gate = interceptor.Arm(expectedArrivals: 1);

        var task = test.CreateService(db)
            .ClaimNextAsync(cancellation.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.Equal(1, gate.Arrivals);
            Assert.False(task.IsCompleted);

            cancellation.Cancel();
        }
        finally
        {
            cancellation.Cancel();
            interceptor.Disarm();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => task);
        }

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(0, stored.AttemptCount);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.LastAttemptAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);

        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
    }
}
