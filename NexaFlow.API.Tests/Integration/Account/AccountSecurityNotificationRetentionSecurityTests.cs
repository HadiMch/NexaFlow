using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationRetentionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationRetentionSecurityTests
{
    [Fact]
    public async Task CancelledCleanup_DoesNotDeleteNotification()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(
            test, AccountSecurityNotificationStatus.Delivered, 40);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService(test).DeleteExpiredAsync(
                cancellation.Token));

        Assert.True(await ExistsAsync(test, item.Id));
    }

    [Fact]
    public async Task ActiveTransaction_IsRejected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await EnsureQueueIsolatedAsync(test);

        var item = await SeedAsync(
            test, AccountSecurityNotificationStatus.Failed, 40);

        await using (var transaction =
            await test.Fixture.Db.Database.BeginTransactionAsync())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateService(test).DeleteExpiredAsync());

            await transaction.RollbackAsync();
        }

        Assert.True(await ExistsAsync(test, item.Id));
    }

    [Fact]
    public async Task RetentionService_HasScopedLifetime()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        using var first = test.Fixture.CreateIndependentScope();
        using var second = test.Fixture.CreateIndependentScope();

        var service = first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationRetentionService>();

        Assert.Same(service, first.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationRetentionService>());

        Assert.NotSame(service, second.ServiceProvider
            .GetRequiredService<AccountSecurityNotificationRetentionService>());
    }
}
