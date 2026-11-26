using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationReconciliationTests
{
    [Theory]
    [InlineData(3, 0)]
    [InlineData(4, 0)]
    [InlineData(3, 3600)]
    public async Task ExhaustedPendingNotification_BecomesFailed(
        int attempts, int dueOffset)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        test.Settings.MaxAttempts = 3;

        await EnsureIsolatedAsync(test);

        var item = await test.SeedAsync(
            attempts: attempts,
            dueOffset: dueOffset);

        Assert.Equal(1, await CreateService(test).ReconcileAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            stored.Status);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now,
            stored.FailedAt);

        Assert.Equal(attempts, stored.AttemptCount);
        Assert.Equal(item.LastAttemptAt, stored.LastAttemptAt);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);

        Assert.Equal(0, await CreateService(test).ReconcileAsync());
    }

    [Fact]
    public async Task RemainingAttempts_PreservesPendingNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureIsolatedAsync(test);

        var item = await test.SeedAsync(
            attempts: test.Settings.MaxAttempts - 1);

        Assert.Equal(0, await CreateService(test).ReconcileAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.AttemptCount, stored.AttemptCount);
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Processing)]
    [InlineData(AccountSecurityNotificationStatus.Delivered)]
    [InlineData(AccountSecurityNotificationStatus.Failed)]
    public async Task NonPendingNotification_RemainsUnchanged(
        AccountSecurityNotificationStatus status)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureIsolatedAsync(test);

        var item = await test.SeedAsync(
            status,
            attempts: test.Settings.MaxAttempts);

        Assert.Equal(0, await CreateService(test).ReconcileAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.LeaseId, stored.LeaseId);
        Assert.Equal(item.FailedAt, stored.FailedAt);
        Assert.Equal(item.DeliveredAt, stored.DeliveredAt);
    }

    [Fact]
    public async Task Reconciliation_RespectsBatchSize()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        test.Settings.BatchSize = 2;

        await EnsureIsolatedAsync(test);

        for (var index = 0; index < 3; index++)
        {
            await test.SeedAsync(
                attempts: test.Settings.MaxAttempts);
        }

        var service = CreateService(test);

        Assert.Equal(2, await service.ReconcileAsync());
        Assert.Equal(1, await service.ReconcileAsync());
        Assert.Equal(0, await service.ReconcileAsync());
    }

    [Fact]
    public async Task CancelledReconciliation_DoesNotModifyNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureIsolatedAsync(test);

        var item = await test.SeedAsync(
            attempts: test.Settings.MaxAttempts);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(test).ReconcileAsync(
                cancellation.Token));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task ActiveTransaction_IsRejected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await using var transaction =
            await test.Fixture.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(test).ReconcileAsync());

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task ReconciliationService_HasScopedLifetime()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<
                AccountSecurityNotificationReconciliationService>();

        Assert.Same(service, first.ServiceProvider
            .GetRequiredService<
                AccountSecurityNotificationReconciliationService>());

        Assert.NotSame(service, second.ServiceProvider
            .GetRequiredService<
                AccountSecurityNotificationReconciliationService>());
    }

    internal static async Task EnsureIsolatedAsync(
        AccountSecurityNotificationClaimTestHelper test)
    {
        Assert.False(await test.Fixture.Db.AccountSecurityNotifications
            .AnyAsync(item =>
                item.Status ==
                    AccountSecurityNotificationStatus.Pending &&
                item.AttemptCount >= test.Settings.MaxAttempts));
    }

    private static AccountSecurityNotificationReconciliationService
        CreateService(AccountSecurityNotificationClaimTestHelper test)
    {
        return new(
            test.Fixture.Db,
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
