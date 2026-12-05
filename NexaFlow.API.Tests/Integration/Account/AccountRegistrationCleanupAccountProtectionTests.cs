using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupAccountProtectionTests
{
    [Theory]
    [InlineData("confirmed")]
    [InlineData("inactive")]
    [InlineData("two-factor")]
    [InlineData("previous-login")]
    [InlineData("security-stamp")]
    [InlineData("email-mismatch")]
    [InlineData("missing-registration")]
    public async Task ProtectedAccount_IsExcludedFromCleanup(
        string reason)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .SingleAsync(item => item.Email == test.Email);

        var userId = user.Id;

        var now = user.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours + 1);

        switch (reason)
        {
            case "confirmed":
                user.EmailConfirmed = true;
                break;

            case "inactive":
                user.IsActive = false;
                break;

            case "two-factor":
                user.TwoFactorEnabled = true;
                break;

            case "previous-login":
                user.LastLoginAt = user.CreatedAt.AddMinutes(1);
                break;

            case "security-stamp":
                user.SecurityStamp =
                    Guid.NewGuid().ToString();
                break;

            case "email-mismatch":
                user.Email =
                    $"changed-{Guid.NewGuid():N}@example.com";
                break;

            case "missing-registration":
                await test.Db.PendingAccountRegistrations
                    .Where(item =>
                        item.Id == confirmation.RequestId)
                    .ExecuteDeleteAsync();
                break;
        }

        await test.Db.SaveChangesAsync();

        test.Db.ChangeTracker.Clear();

        Assert.False(
            await AccountRegistrationCleanupEligibility
                .Query(
                    test.Db,
                    now,
                    test.Settings.UnverifiedAccountRetentionHours)
                .AnyAsync(item => item.Id == userId));

        Assert.True(await test.Db.Users
            .AnyAsync(item => item.Id == userId));
    }
}
