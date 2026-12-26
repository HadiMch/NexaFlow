using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AlreadyRegisteredNotificationTests
{
    [Theory]
    [InlineData(true, true, 1)]
    [InlineData(true, false, 0)]
    [InlineData(false, true, 0)]
    [InlineData(false, false, 0)]
    public async Task DuplicateRegistration_RespectsAccountEligibility(
        bool confirmed,
        bool active,
        int expectedNotifications)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request = test.CreateRequest();
        var service = test.CreateService();

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await service.SubmitAsync(request));

        var user = await test.Db.Users
            .SingleAsync(item => item.Email == test.Email);

        user.EmailConfirmed = confirmed;
        user.IsActive = active;

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        try
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                Assert.Equal(
                    AccountRegistrationSubmissionStatus.Accepted,
                    await service.SubmitAsync(request));
            }

            var notifications = await test.Db
                .AccountSecurityNotifications
                .AsNoTracking()
                .Where(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered)
                .ToListAsync();

            Assert.Equal(
                expectedNotifications,
                notifications.Count);

            foreach (var notification in notifications)
            {
                Assert.Equal(user.Email, notification.RecipientEmail);

                Assert.Equal(
                    AccountSecurityNotificationStatus.Pending,
                    notification.Status);
            }
        }
        finally
        {
            await test.Db.AccountSecurityNotifications
                .Where(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered)
                .ExecuteDeleteAsync();
        }
    }
}