using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationFailureTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationFailureEdgeCaseTests
{
    [Fact]
    public async Task ZeroAttemptProcessingNotification_CanBeRetried()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 0);

        Assert.True(await CreateService(test).MarkFailedAsync(
            item.Id, item.LeaseId!.Value));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(0, stored.AttemptCount);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now.AddSeconds(30),
            stored.NextAttemptAt);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }

    [Fact]
    public async Task BackwardClockMovement_PreservesTimestampConstraint()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        var futureCreationTime =
            AccountSecurityNotificationClaimTestHelper.Now.AddMinutes(5);

        var affected = await test.Fixture.Db.AccountSecurityNotifications
            .Where(n => n.Id == item.Id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(n => n.CreatedAt, futureCreationTime)
                    .SetProperty(n => n.NextAttemptAt, futureCreationTime)
                    .SetProperty(n => n.LastAttemptAt,
                        (DateTime?)futureCreationTime)
                    .SetProperty(n => n.LeaseExpiresAt,
                        (DateTime?)futureCreationTime.AddMinutes(3)));

        Assert.Equal(1, affected);

        Assert.True(await CreateService(test).MarkFailedAsync(
            item.Id, item.LeaseId!.Value));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(futureCreationTime, stored.NextAttemptAt);
        Assert.Equal(futureCreationTime, stored.CreatedAt);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
    }
}
