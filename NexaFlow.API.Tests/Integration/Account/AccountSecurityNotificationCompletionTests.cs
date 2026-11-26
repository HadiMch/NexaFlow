using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationCompletionTests
{
    [Fact]
    public async Task ValidLease_CompletesNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();
        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var before = await test.ReloadAsync(item.Id);

        Assert.True(await CreateService(test).MarkDeliveredAsync(
            item.Id, claim.LeaseId));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            stored.Status);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now,
            stored.DeliveredAt);

        Assert.Equal(before.AttemptCount, stored.AttemptCount);
        Assert.Equal(before.LastAttemptAt, stored.LastAttemptAt);
        Assert.Equal(before.NextAttemptAt, stored.NextAttemptAt);
        Assert.Equal(before.RecipientEmail, stored.RecipientEmail);

        Assert.NotEqual(before.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);
    }

    [Theory]
    [InlineData("wrong-id")]
    [InlineData("wrong-lease")]
    [InlineData("expired")]
    [InlineData("pending")]
    [InlineData("delivered")]
    [InlineData("failed")]
    public async Task InvalidOwnership_DoesNotComplete(
        string scenario)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var status = scenario switch
        {
            "pending" => AccountSecurityNotificationStatus.Pending,
            "delivered" => AccountSecurityNotificationStatus.Delivered,
            "failed" => AccountSecurityNotificationStatus.Failed,
            _ => AccountSecurityNotificationStatus.Processing
        };

        var item = await test.SeedAsync(
            status,
            attempts: 1,
            expired: scenario == "expired");

        var id = scenario == "wrong-id"
            ? Guid.NewGuid()
            : item.Id;

        var lease = scenario == "wrong-lease"
            ? Guid.NewGuid()
            : item.LeaseId ?? Guid.NewGuid();

        Assert.False(await CreateService(test).MarkDeliveredAsync(
            id, lease));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.DeliveredAt, stored.DeliveredAt);
        Assert.Equal(item.FailedAt, stored.FailedAt);
        Assert.Equal(item.LeaseId, stored.LeaseId);
        Assert.Equal(item.LeaseExpiresAt, stored.LeaseExpiresAt);
    }

    [Fact]
    public async Task RepeatedCompletion_IsRejected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        var service = CreateService(test);

        Assert.True(await service.MarkDeliveredAsync(
            item.Id, item.LeaseId!.Value));

        var before = await test.ReloadAsync(item.Id);

        Assert.False(await service.MarkDeliveredAsync(
            item.Id, item.LeaseId.Value));

        var after = await test.ReloadAsync(item.Id);

        Assert.Equal(before.DeliveredAt, after.DeliveredAt);
        Assert.Equal(before.ConcurrencyStamp, after.ConcurrencyStamp);
    }

    [Fact]
    public async Task ConcurrentCompletion_OnlyOneSucceeds()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var firstDb = first.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var secondDb = second.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var results = await Task.WhenAll(
            CreateService(test, firstDb).MarkDeliveredAsync(
                item.Id, item.LeaseId!.Value, timeout.Token),

            CreateService(test, secondDb).MarkDeliveredAsync(
                item.Id, item.LeaseId.Value, timeout.Token));

        Assert.Single(results, result => result);
        Assert.Single(results, result => !result);

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Delivered,
            stored.Status);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.NotNull(stored.DeliveredAt);
    }

    [Fact]
    public async Task CancelledCompletion_DoesNotModifyNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(test).MarkDeliveredAsync(
                item.Id, item.LeaseId!.Value, cancellation.Token));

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

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        await using (var transaction =
            await test.Fixture.Db.Database.BeginTransactionAsync())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateService(test).MarkDeliveredAsync(
                    item.Id, item.LeaseId!.Value));

            await transaction.RollbackAsync();
        }

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task CompletionService_HasScopedLifetime()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationCompletionService>();

        Assert.Same(service, first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationCompletionService>());

        Assert.NotSame(service, second.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationCompletionService>());
    }

    private static AccountSecurityNotificationCompletionService
        CreateService(
            AccountSecurityNotificationClaimTestHelper test,
            AppDbContext? db = null)
    {
        db ??= test.Fixture.Db;

        var clock = new FixedClock(new DateTimeOffset(
            AccountSecurityNotificationClaimTestHelper.Now));

        return new(
            db,
            clock,
            new AccountSecurityNotificationLeaseService(db, clock));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
