using NexaFlow.API.Models;

using static NexaFlow.API.Tests.Integration.Account
    .AccountSecurityNotificationFailureTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountSecurityNotificationQueue")]
public sealed class AccountSecurityNotificationFailureTests
{
    [Theory]
    [InlineData(1, 30)]
    [InlineData(2, 60)]
    [InlineData(3, 120)]
    [InlineData(4, 240)]
    public async Task RetryableFailure_SchedulesNextAttempt(
        int attempts, int delaySeconds)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: attempts);

        Assert.True(await CreateService(test).MarkFailedAsync(
            item.Id, item.LeaseId!.Value));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            stored.Status);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now
                .AddSeconds(delaySeconds),
            stored.NextAttemptAt);

        Assert.Equal(attempts, stored.AttemptCount);
        Assert.Equal(item.LastAttemptAt, stored.LastAttemptAt);
        Assert.Equal(item.RecipientEmail, stored.RecipientEmail);

        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.DeliveredAt);

        Assert.Null(await test.CreateService().ClaimNextAsync());
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, false)]
    [InlineData(1, true)]
    [InlineData(3, true)]
    public async Task TerminalFailure_DoesNotScheduleRetry(
        int attempts, bool permanent)
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: attempts);

        Assert.True(await CreateService(test).MarkFailedAsync(
            item.Id,
            item.LeaseId!.Value,
            permanentFailure: permanent));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            stored.Status);

        Assert.Equal(
            AccountSecurityNotificationClaimTestHelper.Now,
            stored.FailedAt);

        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Equal(attempts, stored.AttemptCount);
        Assert.Equal(item.LastAttemptAt, stored.LastAttemptAt);

        Assert.NotEqual(item.ConcurrencyStamp, stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
    }

    [Fact]
    public async Task CustomMaximumAttempts_IsRespected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        test.Settings.MaxAttempts = 2;

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 2);

        Assert.True(await CreateService(test).MarkFailedAsync(
            item.Id, item.LeaseId!.Value));

        Assert.Equal(
            AccountSecurityNotificationStatus.Failed,
            (await test.ReloadAsync(item.Id)).Status);
    }

    [Fact]
    public async Task RepeatedFailure_IsRejected()
    {
        await using var test =
            new AccountSecurityNotificationClaimTestHelper();

        var item = await test.SeedAsync(
            AccountSecurityNotificationStatus.Processing,
            attempts: 1);

        var service = CreateService(test);

        Assert.True(await service.MarkFailedAsync(
            item.Id, item.LeaseId!.Value));

        var before = await test.ReloadAsync(item.Id);

        Assert.False(await service.MarkFailedAsync(
            item.Id, item.LeaseId.Value));

        var after = await test.ReloadAsync(item.Id);

        Assert.Equal(before.NextAttemptAt, after.NextAttemptAt);
        Assert.Equal(before.Status, after.Status);
        Assert.Equal(before.ConcurrencyStamp, after.ConcurrencyStamp);
    }
}
