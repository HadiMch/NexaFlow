using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryClaimEligibilityTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("consumed")]
    [InlineData("cancelled")]
    [InlineData("confirmed")]
    [InlineData("inactive")]
    [InlineData("email")]
    [InlineData("normalized-email")]
    [InlineData("security-stamp")]
    [InlineData("password-hash")]
    public async Task IneligibleRegistration_IsNotClaimed(
        string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryClaimTestHelper();

        await test.EnsureQueueIsolatedAsync();

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

        var item = await test.SeedAsync(
            configure: (user, registration, delivery) =>
            {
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
                        user.EmailConfirmed = true;
                        break;

                    case "inactive":
                        user.IsActive = false;
                        break;

                    case "email":
                        user.Email = $"changed-{Guid.NewGuid():N}@example.com";
                        break;

                    case "normalized-email":
                        user.NormalizedEmail =
                            $"CHANGED-{Guid.NewGuid():N}@EXAMPLE.COM";
                        break;

                    case "security-stamp":
                        user.SecurityStamp = Guid.NewGuid().ToString();
                        break;

                    case "password-hash":
                        user.PasswordHash = null;
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(reason));
                }
            });

        Assert.Null(await test.CreateService().ClaimNextAsync());

        var stored = await test.ReloadAsync(item.Id);

        Assert.Equal(AccountRegistrationDeliveryStatus.Pending,
            stored.Status);

        Assert.Equal(item.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Equal(item.ProtectedToken, stored.ProtectedToken);
        Assert.Equal(item.NextAttemptAt, stored.NextAttemptAt);
        Assert.Equal(0, stored.AttemptCount);

        Assert.Null(stored.LastAttemptAt);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
    }
}
