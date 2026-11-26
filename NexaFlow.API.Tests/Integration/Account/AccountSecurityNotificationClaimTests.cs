using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationClaimTests
{
    [Fact]
    public async Task DueNotification_IsClaimedAndPersisted()
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        await test.EnsureQueueIsolatedAsync();
        var item = await test.SeedAsync();
        var claim = await test.CreateService().ClaimNextAsync();
        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.NotificationId);
        Assert.Equal(item.UserId, claim.UserId);
        Assert.Equal(item.EventId, claim.EventId);
        Assert.Equal(item.Type, claim.Type);
        Assert.Equal(item.RecipientEmail, claim.RecipientEmail);
        Assert.NotEqual(Guid.Empty, claim.LeaseId);
        Assert.Equal(1, claim.AttemptCount);
        var stored = await test.ReloadAsync(item.Id);
        Assert.Equal(AccountSecurityNotificationStatus.Processing, stored.Status);
        Assert.Equal(claim.LeaseId, stored.LeaseId);
        Assert.Equal(claim.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(1, stored.AttemptCount);
        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
    }

    [Fact]
    public async Task NoDueNotification_ReturnsNull()
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        await test.EnsureQueueIsolatedAsync();
        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Theory]
    [InlineData(AccountSecurityNotificationStatus.Pending, 0, 1, false)]
    [InlineData(AccountSecurityNotificationStatus.Processing, 1, 0, false)]
    [InlineData(AccountSecurityNotificationStatus.Processing, 1, 0, true)]
    [InlineData(AccountSecurityNotificationStatus.Delivered, 1, 0, false)]
    [InlineData(AccountSecurityNotificationStatus.Failed, 1, 0, false)]
    [InlineData(AccountSecurityNotificationStatus.Pending, 5, 0, false)]
    public async Task IneligibleNotification_IsNotModified(
        AccountSecurityNotificationStatus status, int attempts, int offset, bool expired)
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        await test.EnsureQueueIsolatedAsync();
        var item = await test.SeedAsync(status, attempts, offset, expired);
        Assert.Null(await test.CreateService().ClaimNextAsync());
        var stored = await test.ReloadAsync(item.Id);
        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.LeaseId, stored.LeaseId);
        Assert.Equal(item.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(item.LastAttemptAt, stored.LastAttemptAt);
    }

    [Fact]
    public async Task LastAllowedAttempt_IsClaimed()
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        await test.EnsureQueueIsolatedAsync();
        test.Settings.MaxAttempts = 3;
        var item = await test.SeedAsync(attempts: 2);
        var claim = await test.CreateService().ClaimNextAsync();
        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.NotificationId);
        Assert.Equal(3, claim.AttemptCount);
        Assert.Equal(3, (await test.ReloadAsync(item.Id)).AttemptCount);
        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Fact]
    public async Task Claim_UsesInjectedClockAndLeaseDuration()
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        await test.EnsureQueueIsolatedAsync();
        test.Settings.LeaseDurationSeconds = 90;
        var item = await test.SeedAsync();
        var claim = await test.CreateService().ClaimNextAsync();
        Assert.NotNull(claim);
        Assert.Equal(item.Id, claim.NotificationId);
        var now = AccountSecurityNotificationClaimTestHelper.Now;
        Assert.Equal(now.AddSeconds(90), claim.LeaseExpiresAt);
        Assert.Equal(now, (await test.ReloadAsync(item.Id)).LastAttemptAt);
    }

    [Fact]
    public async Task CancelledClaim_DoesNotModifyNotification()
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        await test.EnsureQueueIsolatedAsync();
        var item = await test.SeedAsync();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            test.CreateService().ClaimNextAsync(cancellation.Token));
        var stored = await test.ReloadAsync(item.Id);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(0, stored.AttemptCount);
    }

    [Fact]
    public async Task ActiveTransaction_IsRejected()
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        await test.EnsureQueueIsolatedAsync();
        var item = await test.SeedAsync();
        await using (var transaction = await test.Fixture.Db.Database.BeginTransactionAsync())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => test.CreateService().ClaimNextAsync());
            await transaction.RollbackAsync();
        }
        Assert.Equal(item.ConcurrencyStamp, (await test.ReloadAsync(item.Id)).ConcurrencyStamp);
    }

    [Fact]
    public async Task ClaimService_IsRegisteredWithScopedLifetime()
    {
        await using var test = new AccountSecurityNotificationClaimTestHelper();
        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();
        var service = first.ServiceProvider.GetRequiredService<AccountSecurityNotificationClaimService>();
        Assert.Same(service, first.ServiceProvider.GetRequiredService<AccountSecurityNotificationClaimService>());
        Assert.NotSame(service, second.ServiceProvider.GetRequiredService<AccountSecurityNotificationClaimService>());
    }
}
