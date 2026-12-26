using Microsoft.EntityFrameworkCore;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupDeletionProtectionTests
{
    [Theory]
    [InlineData("confirmed")]
    [InlineData("inactive")]
    [InlineData("recent")]
    [InlineData("registration-disabled")]
    [InlineData("delivery-disabled")]
    public async Task ProtectedAccount_IsNotDeleted(
        string reason)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .SingleAsync(item => item.Email == test.Email);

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

            case "recent":
                now = user.CreatedAt.AddMinutes(10);
                break;

            case "registration-disabled":
                test.Settings.Enabled = false;
                break;

            case "delivery-disabled":
                test.DeliverySettings.Enabled = false;
                break;
        }

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        Assert.False(
            await test.CreateCleanup(now)
                .DeleteEligibleAccountAsync(user.Id));

        Assert.True(await test.Db.Users
            .AnyAsync(item => item.Id == user.Id));

        Assert.True(await test.Db.PendingAccountRegistrations
            .AnyAsync(item =>
                item.Id == confirmation.RequestId));

        Assert.True(await test.Db.AccountRegistrationDeliveries
            .AnyAsync(item =>
                item.RegistrationId == confirmation.RequestId));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }

    [Fact]
    public async Task UnknownAccount_IsNotDeleted()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        Assert.False(
            await test.CreateCleanup(DateTime.UtcNow)
                .DeleteEligibleAccountAsync(
                    Guid.NewGuid().ToString()));
    }
}
