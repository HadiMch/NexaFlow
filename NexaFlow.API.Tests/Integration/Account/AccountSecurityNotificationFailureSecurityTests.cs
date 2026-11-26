using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationFailureTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationFailureSecurityTests
{
    [Theory]
    [InlineData("wrong-id")]
    [InlineData("wrong-lease")]
    [InlineData("expired")]
    [InlineData("pending")]
    [InlineData("delivered")]
    [InlineData("failed")]
    public async Task InvalidOwnership_DoesNotModifyNotification(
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

        Assert.False(await CreateService(test).MarkFailedAsync(
            id, lease));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.AttemptCount, stored.AttemptCount);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Equal(item.LastAttemptAt, stored.LastAttemptAt);
        Assert.Equal(item.LeaseId, stored.LeaseId);
        Assert.Equal(item.LeaseExpiresAt, stored.LeaseExpiresAt);
        Assert.Equal(item.DeliveredAt, stored.DeliveredAt);
        Assert.Equal(item.FailedAt, stored.FailedAt);
    }

    [Fact]
    public async Task CancelledFailure_DoesNotModifyNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(test).MarkFailedAsync(
                item.Id,
                item.LeaseId!.Value,
                cancellationToken: cancellation.Token));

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
                () => CreateService(test).MarkFailedAsync(
                    item.Id, item.LeaseId!.Value));

            await transaction.RollbackAsync();
        }

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(item.Status, stored.Status);
        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
    }

    [Fact]
    public async Task FailureService_HasScopedLifetime()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationFailureService>();

        Assert.Same(service, first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationFailureService>());

        Assert.NotSame(service, second.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationFailureService>());
    }
}
