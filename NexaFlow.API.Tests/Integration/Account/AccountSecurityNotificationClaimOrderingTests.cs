using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationClaimOrderingTests
{
    [Fact]
    public async Task EarliestNextAttempt_IsClaimedFirst()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var latest = await test.SeedAsync(dueOffset: -10);
        var earliest = await test.SeedAsync(dueOffset: -30);
        var middle = await test.SeedAsync(dueOffset: -20);

        var service = test.CreateService();

        Assert.Equal(
            earliest.Id,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Equal(
            middle.Id,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Equal(
            latest.Id,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Null(await service.ClaimNextAsync());
    }

    [Fact]
    public async Task EqualNextAttempt_OldestCreationWins()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var newest = await test.SeedAsync(
            dueOffset: -10,
            createdOffset: -100);

        var oldest = await test.SeedAsync(
            dueOffset: -10,
            createdOffset: -300);

        var service = test.CreateService();

        Assert.Equal(
            oldest.Id,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Equal(
            newest.Id,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Null(await service.ClaimNextAsync());
    }

    [Fact]
    public async Task EqualTimestamps_LowestIdWins()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var lowerId = Guid.Parse(
            "10000000-0000-0000-0000-000000000001");

        var higherId = Guid.Parse(
            "20000000-0000-0000-0000-000000000001");

        await test.SeedAsync(id: higherId);
        await test.SeedAsync(id: lowerId);

        var service = test.CreateService();

        Assert.Equal(
            lowerId,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Equal(
            higherId,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Null(await service.ClaimNextAsync());
    }

    [Fact]
    public async Task IneligibleNotifications_AreSkipped()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var excluded = new[]
        {
            await test.SeedAsync(
                AccountSecurityNotificationStatus.Processing,
                attempts: 1,
                dueOffset: -100),

            await test.SeedAsync(
                AccountSecurityNotificationStatus.Delivered,
                attempts: 1,
                dueOffset: -90),

            await test.SeedAsync(
                AccountSecurityNotificationStatus.Failed,
                attempts: 5,
                dueOffset: -80),

            await test.SeedAsync(
                attempts: test.Settings.MaxAttempts,
                dueOffset: -70),

            await test.SeedAsync(dueOffset: 1)
        };

        var eligible = await test.SeedAsync(dueOffset: -10);

        var service = test.CreateService();

        Assert.Equal(
            eligible.Id,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Null(await service.ClaimNextAsync());

        foreach (var item in excluded)
        {
            var stored = await test.ReloadAsync(item.Id);

            Assert.Equal(item.Status, stored.Status);
            Assert.Equal(item.AttemptCount, stored.AttemptCount);
            Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
            Assert.Equal(item.LeaseId, stored.LeaseId);
        }
    }

    [Fact]
    public async Task ExactDueTime_IsEligible()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var future = await test.SeedAsync(dueOffset: 1);
        var due = await test.SeedAsync(dueOffset: 0);

        var service = test.CreateService();

        Assert.Equal(
            due.Id,
            (await service.ClaimNextAsync())?.NotificationId);

        Assert.Null(await service.ClaimNextAsync());

        var stored = await test.ReloadAsync(future.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(0, stored.AttemptCount);
        Assert.Equal(future.ConcurrencyStamp, stored.ConcurrencyStamp);
    }
}
