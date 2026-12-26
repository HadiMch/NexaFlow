using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationCleanupNotificationProtectionTests
{
    [Fact]
    public async Task ExistingSecurityNotification_ProtectsAccount()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        await test.SubmitAndCreateConfirmationAsync();

        var user = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        var notification = new AccountSecurityNotification
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RecipientEmail = test.Email,
            EventId = Guid.NewGuid(),
            Type = Enum.GetValues<AccountSecurityNotificationType>()
                .First(),
            Status = AccountSecurityNotificationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        notification.NextAttemptAt = notification.CreatedAt;

        test.Db.AccountSecurityNotifications.Add(notification);

        try
        {
            await test.Db.SaveChangesAsync();
            test.Db.ChangeTracker.Clear();

            var now = user.CreatedAt.AddHours(
                test.Settings.UnverifiedAccountRetentionHours + 1);

            Assert.False(
                await test.CreateCleanup(now)
                    .DeleteEligibleAccountAsync(user.Id));

            Assert.True(await test.Db.Users.AnyAsync(
                item => item.Id == user.Id));

            Assert.True(await test.Db.AccountSecurityNotifications
                .AnyAsync(item => item.Id == notification.Id));
        }
        finally
        {
            test.Db.ChangeTracker.Clear();

            await test.Db.AccountSecurityNotifications
                .Where(item => item.Id == notification.Id)
                .ExecuteDeleteAsync();
        }
    }
}
