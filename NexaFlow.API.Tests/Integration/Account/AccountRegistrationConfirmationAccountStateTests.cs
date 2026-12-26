using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationConfirmationAccountStateTests
{
    [Theory]
    [InlineData("inactive")]
    [InlineData("confirmed")]
    [InlineData("security-stamp")]
    [InlineData("email")]
    [InlineData("normalized-email")]
    [InlineData("password-hash")]
    [InlineData("two-factor")]
    [InlineData("locked")]
    public async Task IneligibleAccount_CannotCompleteRegistration(
        string reason)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request =
            await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .SingleAsync(item => item.Email == test.Email);

        switch (reason)
        {
            case "inactive":
                user.IsActive = false;
                break;

            case "confirmed":
                user.EmailConfirmed = true;
                break;

            case "security-stamp":
                user.SecurityStamp = Guid.NewGuid().ToString();
                break;

            case "email":
                user.Email = "changed@example.com";
                break;

            case "normalized-email":
                user.NormalizedEmail =
                    $"CHANGED-{Guid.NewGuid():N}@EXAMPLE.COM";
                break;

            case "password-hash":
                user.PasswordHash = null;
                break;

            case "two-factor":
                user.TwoFactorEnabled = true;
                break;

            case "locked":
                user.LockoutEnd =
                    DateTimeOffset.UtcNow.AddMinutes(15);
                break;
        }

        var userId = user.Id;

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        try
        {
            Assert.Equal(
                AccountRegistrationConfirmationStatus.InvalidVerification,
                await test.CreateConfirmation()
                    .ConfirmAsync(request));

            var registration =
                await test.Db.PendingAccountRegistrations
                    .AsNoTracking()
                    .SingleAsync(item =>
                        item.Id == request.RequestId);

            Assert.Null(registration.ConsumedAt);

            Assert.False(await test.Db.WorkspaceMemberships
                .AnyAsync(item => item.UserId == userId));

            Assert.Null(test.Db.Database.CurrentTransaction);
        }
        finally
        {
            await test.Db.Users
                .Where(item => item.Id == userId)
                .ExecuteDeleteAsync();
        }
    }
}
