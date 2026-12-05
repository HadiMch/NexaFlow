using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationResendEligibilityTests
{
    [Theory]
    [InlineData("inactive")]
    [InlineData("confirmed")]
    [InlineData("two-factor")]
    [InlineData("security-stamp")]
    [InlineData("password-hash")]
    [InlineData("email-mismatch")]
    [InlineData("retention-expired")]
    [InlineData("cancelled")]
    [InlineData("consumed")]
    public async Task IneligibleRegistration_DoesNotIssueReplacement(
        string reason)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var registration =
            await test.Db.PendingAccountRegistrations
                .Include(item => item.User)
                .SingleAsync(item =>
                    item.Id == confirmation.RequestId);

        var now = registration.CreatedAt.AddMinutes(
            test.Settings.ResendCooldownMinutes);

        switch (reason)
        {
            case "inactive":
                registration.User.IsActive = false;
                break;

            case "confirmed":
                registration.User.EmailConfirmed = true;
                break;

            case "two-factor":
                registration.User.TwoFactorEnabled = true;
                break;

            case "security-stamp":
                registration.User.SecurityStamp =
                    Guid.NewGuid().ToString();
                break;

            case "password-hash":
                registration.User.PasswordHash = null;
                break;

            case "email-mismatch":
                registration.Email =
                    $"changed-{Guid.NewGuid():N}@example.com";
                break;

            case "retention-expired":
                now = registration.User.CreatedAt.AddHours(
                    test.Settings.UnverifiedAccountRetentionHours);
                break;

            case "cancelled":
                registration.CancelledAt = registration.CreatedAt;
                break;

            case "consumed":
                registration.ConsumedAt = registration.CreatedAt;
                break;
        }

        registration.ConcurrencyStamp = Guid.NewGuid();

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        var before = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == confirmation.RequestId);

        var result = await test.CreateResend(now)
            .ResendAsync(new ResendRegistrationVerificationDto
            {
                Email = test.Email
            });

        Assert.Equal(
            AccountRegistrationResendStatus.Accepted,
            result);

        var stored = Assert.Single(
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .Where(item =>
                    item.UserId == before.UserId)
                .ToListAsync());

        Assert.Equal(before.Id, stored.Id);
        Assert.Equal(before.TokenHash, stored.TokenHash);
        Assert.Equal(before.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(before.CancelledAt, stored.CancelledAt);
        Assert.Equal(before.ConsumedAt, stored.ConsumedAt);

        Assert.Equal(1, await test.Db.AccountRegistrationDeliveries
            .CountAsync(item =>
                item.RegistrationId == before.Id));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }
}
