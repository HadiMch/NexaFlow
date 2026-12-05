using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryFailureTests
{
    [Theory]
    [InlineData(0, 30)]
    [InlineData(1, 60)]
    [InlineData(2, 120)]
    [InlineData(3, 240)]
    public async Task TemporaryFailure_SchedulesRetry(
        int previousAttempts,
        int expectedDelay)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync(
            attempts: previousAttempts);

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var processing = await test.ReloadAsync(item.Id);

        var now =
            AccountRegistrationDeliveryClaimTestHelper.Now.AddSeconds(5);

        Assert.True(await test.CreateFailure(now)
            .FailAsync(item.Id, claim.LeaseId, permanent: false));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(now.AddSeconds(expectedDelay), stored.NextAttemptAt);
        Assert.Equal(previousAttempts + 1, stored.AttemptCount);
        Assert.Equal(processing.LastAttemptAt, stored.LastAttemptAt);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);

        Assert.NotEqual(
            processing.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.CancelledAt);

        Assert.False(await test.CreateFailure(now)
            .FailAsync(item.Id, claim.LeaseId, permanent: false));
    }

    [Theory]
    [InlineData("permanent")]
    [InlineData("maximum-attempts")]
    [InlineData("registration-expiry")]
    public async Task TerminalFailure_RemovesProtectedToken(
        string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var item = await test.SeedAsync(
            attempts: reason == "maximum-attempts" ? 4 : 0,
            configure: (user, registration, delivery) =>
            {
                if (reason == "registration-expiry")
                {
                    registration.ExpiresAt = now.AddSeconds(30);
                }
            });

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var processing = await test.ReloadAsync(item.Id);

        now = now.AddSeconds(5);

        Assert.True(await test.CreateFailure(now)
            .FailAsync(
                item.Id,
                claim.LeaseId,
                permanent: reason == "permanent"));

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Failed,
            stored.Status);

        Assert.Equal(now, stored.FailedAt);
        Assert.Equal(claim.AttemptCount, stored.AttemptCount);

        Assert.NotEqual(
            processing.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);
        Assert.Null(stored.CancelledAt);
    }
}
