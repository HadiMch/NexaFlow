using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupRequestProtectionTests
{
    [Theory]
    [InlineData("consumed")]
    [InlineData("unexpired")]
    [InlineData("future-created")]
    public async Task ProtectedRegistration_IsExcludedFromCleanup(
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

        var now = registration.User.CreatedAt.AddHours(
            test.Settings.UnverifiedAccountRetentionHours + 1);

        switch (reason)
        {
            case "consumed":
                registration.ConsumedAt =
                    registration.CreatedAt;
                break;

            case "unexpired":
                registration.ExpiresAt = now.AddMinutes(15);
                break;

            case "future-created":
                registration.CreatedAt = now.AddMinutes(1);
                registration.ExpiresAt = now.AddMinutes(31);
                break;
        }

        registration.ConcurrencyStamp = Guid.NewGuid();

        await test.Db.SaveChangesAsync();

        test.Db.ChangeTracker.Clear();

        Assert.False(
            await AccountRegistrationCleanupEligibility
                .Query(
                    test.Db,
                    now,
                    test.Settings.UnverifiedAccountRetentionHours)
                .AnyAsync(item =>
                    item.Id == registration.UserId));

        Assert.True(await test.Db.PendingAccountRegistrations
            .AnyAsync(item =>
                item.Id == confirmation.RequestId));
    }
}
