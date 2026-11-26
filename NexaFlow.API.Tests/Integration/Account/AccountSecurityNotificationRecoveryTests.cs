using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationRecoveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationRecoveryTests
{
    [Theory]
    [InlineData(0, 30)]
    [InlineData(1, 30)]
    [InlineData(2, 60)]
    [InlineData(3, 120)]
    [InlineData(4, 240)]
    public async Task ExpiredLease_SchedulesRetry(
        int attempts, int delay)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: attempts,
            expired: true);

        Assert.Equal(1, await CreateService(test).RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now
                .AddSeconds(delay),
            stored.NextAttemptAt);

        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.LastAttemptAt, stored.LastAttemptAt);
        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public async Task ExhaustedAttempts_BecomeTerminalFailure(
        int attempts)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: attempts,
            expired: true);

        Assert.Equal(1, await CreateService(test).RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            stored.Status);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now,
            stored.FailedAt);

        Assert.Equal(attempts, stored.AttemptCount);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Pending)]
    [InlineData(AccountSecurityNotificationStatus.Processing)]
    [InlineData(AccountSecurityNotificationStatus.Delivered)]
    [InlineData(AccountSecurityNotificationStatus.Failed)]
    public async Task IneligibleNotification_RemainsUnchanged(
        AccountSecurityNotificationStatus status)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        var item = await test.SeedAsync(status, attempts: 1);

        Assert.Equal(0, await CreateService(test).RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.LeaseId, stored.LeaseId);
        Assert.Equal(item.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
    }

    [Fact]
    public async Task ExactLeaseExpiration_IsRecoverable()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        await test.Fixture.Db.AccountSecurityNotifications
            .Where(n => n.Id == item.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                n => n.LeaseExpiresAt,
                (DateTime?)AccountSecurityNotificationClaimTestHelper.Now));

        Assert.Equal(1, await CreateService(test).RecoverExpiredAsync());

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            (await test.ReloadAsync(item.Id)).Status);
    }

    [Fact]
    public async Task Recovery_RespectsBatchSize()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        test.Settings.BatchSize = 2;

        for (var i = 0; i < 3; i++)
        {
            await test.SeedAsync(
                AccountSecurityNotificationStatus.Processing,
                attempts: 1,
                expired: true);
        }

        var service = CreateService(test);

        Assert.Equal(2, await service.RecoverExpiredAsync());
        Assert.Equal(1, await service.RecoverExpiredAsync());
        Assert.Equal(0, await service.RecoverExpiredAsync());
    }

    [Fact]
    public async Task CancelledRecovery_DoesNotModifyNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureRecoveryQueueIsolatedAsync(test);

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1,
            expired: true);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(test).RecoverExpiredAsync(
                cancellation.Token));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.LeaseId, stored.LeaseId);
    }

    [Fact]
    public async Task ActiveTransaction_IsRejected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await using var transaction =
            await test.Fixture.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(test).RecoverExpiredAsync());

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task RecoveryService_HasScopedLifetime()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationRecoveryService>();

        Assert.Same(service, first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationRecoveryService>());

        Assert.NotSame(service, second.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationRecoveryService>());
    }
}
