using NexaFlow.API.Models;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationRetentionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationRetentionTests
{
    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Delivered)]
    [InlineData(AccountSecurityNotificationStatus.Failed)]
    public async Task ExpiredTerminalNotification_IsDeleted(
        AccountSecurityNotificationStatus status)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(test, status, 31);

        Assert.Equal(1, await CreateService(test).DeleteExpiredAsync());

        Assert.False(await ExistsAsync(test, item.Id));
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Delivered)]
    [InlineData(AccountSecurityNotificationStatus.Failed)]
    public async Task ExactRetentionBoundary_IsDeleted(
        AccountSecurityNotificationStatus status)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(test, status, 30);

        Assert.Equal(1, await CreateService(test).DeleteExpiredAsync());

        Assert.False(await ExistsAsync(test, item.Id));
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Delivered)]
    [InlineData(AccountSecurityNotificationStatus.Failed)]
    public async Task RetentionNotReached_IsPreserved(
        AccountSecurityNotificationStatus status)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(
            test, status, 30, offsetSeconds: 1);

        Assert.Equal(0, await CreateService(test).DeleteExpiredAsync());

        Assert.True(await ExistsAsync(test, item.Id));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Pending)]
    [InlineData(AccountSecurityNotificationStatus.Processing)]
    public async Task NonTerminalNotification_IsNeverDeleted(
        AccountSecurityNotificationStatus status)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(test, status, 365);

        Assert.Equal(0, await CreateService(test).DeleteExpiredAsync());

        Assert.True(await ExistsAsync(test, item.Id));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.LeaseId, stored.LeaseId);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task IndependentRetentionPeriods_AreRespected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        test.Settings.DeliveredRetentionDays = 7;
        test.Settings.FailedRetentionDays = 30;

        await EnsureQueueIsolatedAsync(test);

        var delivered = await SeedAsync(
            test, AccountSecurityNotificationStatus.Delivered, 10);

        var failed = await SeedAsync(
            test, AccountSecurityNotificationStatus.Failed, 10);

        Assert.Equal(1, await CreateService(test).DeleteExpiredAsync());

        Assert.False(await ExistsAsync(test, delivered.Id));
        Assert.True(await ExistsAsync(test, failed.Id));
    }

    [Fact]
    public async Task Cleanup_RespectsBatchSizeAndOrdering()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        test.Settings.BatchSize = 2;

        await EnsureQueueIsolatedAsync(test);

        var newest = await SeedAsync(
            test, AccountSecurityNotificationStatus.Delivered, 31);

        var oldest = await SeedAsync(
            test, AccountSecurityNotificationStatus.Failed, 50);

        var middle = await SeedAsync(
            test, AccountSecurityNotificationStatus.Delivered, 40);

        var service = CreateService(test);

        Assert.Equal(2, await service.DeleteExpiredAsync());

        Assert.False(await ExistsAsync(test, oldest.Id));
        Assert.False(await ExistsAsync(test, middle.Id));
        Assert.True(await ExistsAsync(test, newest.Id));

        Assert.Equal(1, await service.DeleteExpiredAsync());
        Assert.Equal(0, await service.DeleteExpiredAsync());

        Assert.False(await ExistsAsync(test, newest.Id));
    }
}
