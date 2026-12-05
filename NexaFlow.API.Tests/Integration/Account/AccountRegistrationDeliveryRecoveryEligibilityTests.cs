using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryRecoveryEligibilityTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    [InlineData("confirmed")]
    [InlineData("inactive")]
    [InlineData("security-stamp")]
    [InlineData("email")]
    [InlineData("normalized-email")]
    [InlineData("password-hash")]
    public async Task IneligibleRegistration_CancelsExpiredDelivery(
        string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var item = await test.SeedAsync();

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        var registration = await test.Fixture.Db
            .PendingAccountRegistrations
            .Include(request => request.User)
            .SingleAsync(request =>
                request.Id == item.RegistrationId);

        var now = claim.LeaseExpiresAt;

        switch (reason)
        {
            case "expired":
                registration.ExpiresAt = now;
                break;

            case "consumed":
                registration.ConsumedAt = now;
                break;

            case "cancelled":
                registration.CancelledAt = now;
                break;

            case "confirmed":
                registration.User.EmailConfirmed = true;
                break;

            case "inactive":
                registration.User.IsActive = false;
                break;

            case "security-stamp":
                registration.User.SecurityStamp =
                    Guid.NewGuid().ToString();
                break;

            case "email":
                registration.User.Email =
                    $"changed-{Guid.NewGuid():N}@example.com";
                break;

            case "normalized-email":
                registration.User.NormalizedEmail =
                    $"CHANGED-{Guid.NewGuid():N}@EXAMPLE.COM";
                break;

            case "password-hash":
                registration.User.PasswordHash = null;
                break;
        }

        registration.ConcurrencyStamp = Guid.NewGuid();

        await test.Fixture.Db.SaveChangesAsync();

        test.Fixture.Db.ChangeTracker.Clear();

        Assert.Equal(1, await test.CreateRecovery(now)
            .RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(AccountRegistrationDeliveryStatus.Cancelled,
            stored.Status);

        Assert.Equal(now, stored.CancelledAt);
        Assert.Equal(1, stored.AttemptCount);

        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.FailedAt);
        Assert.Null(stored.DeliveredAt);
    }

    [Fact]
    public async Task RetryWouldReachExpiration_ProducesTerminalFailure()
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var item = await test.SeedAsync(
            configure: (user, registration, delivery) =>
                registration.ExpiresAt = now.AddSeconds(
                    test.Settings.LeaseDurationSeconds + 30));

        var claim = await test.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);

        Assert.Equal(1, await test.CreateRecovery(
                claim.LeaseExpiresAt)
            .RecoverExpiredAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(AccountRegistrationDeliveryStatus.Failed,
            stored.Status);

        Assert.Equal(claim.LeaseExpiresAt, stored.FailedAt);
        Assert.Null(stored.ProtectedToken);
        Assert.Null(stored.LeaseId);
    }
}
