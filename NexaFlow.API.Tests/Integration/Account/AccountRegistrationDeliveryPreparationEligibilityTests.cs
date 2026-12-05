using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationDeliveryPreparationEligibilityTests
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
    public async Task RegistrationBecomesIneligible_PreventsPreparation(
        string reason)
    {
        await using var test =
            new AccountRegistrationDeliveryPreparationTestHelper();

        var seeded = await test.SeedAndClaimAsync();

        Assert.True(await test.CreateEligibility()
            .IsEligibleAsync(seeded.Claim));

        var registration = await test.Queue.Fixture.Db
            .PendingAccountRegistrations
            .Include(item => item.User)
            .SingleAsync(item =>
                item.Id == seeded.Claim.RegistrationId);

        var now = AccountRegistrationDeliveryClaimTestHelper.Now;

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

        await test.Queue.Fixture.Db.SaveChangesAsync();

        test.Queue.Fixture.Db.ChangeTracker.Clear();

        Assert.False(await test.CreateEligibility()
            .IsEligibleAsync(seeded.Claim));

        var prepared = await test.CreatePreparation()
            .PrepareAsync(seeded.Claim);

        Assert.Equal(
            AccountRegistrationDeliveryPreparationResult
                .RegistrationIneligible,
            prepared.Result);

        Assert.Null(prepared.Message);
        Assert.Null(prepared.ExpiresAt);

        var stored = await test.Queue.ReloadAsync(
            seeded.Delivery.Id);

        Assert.Equal(seeded.Delivery.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(seeded.Delivery.ProtectedToken,
            stored.ProtectedToken);
    }
}
