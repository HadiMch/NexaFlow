using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AlreadyRegisteredNotificationCooldownTests
{
    [Theory]
    [InlineData(23, 1, false)]
    [InlineData(25, 2, false)]
    [InlineData(25, 1, true)]
    [InlineData(72, 1, true)]
    public async Task DeliveredNotification_RespectsCooldown(
        int elapsedHours,
        int expectedCount,
        bool delayedDelivery)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var service = test.CreateService();
        var request = test.CreateRequest();

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Accepted,
            await service.SubmitAsync(request));

        var user = await test.Db.Users
            .SingleAsync(item => item.Email == test.Email);

        user.EmailConfirmed = true;
        user.IsActive = true;

        await test.Db.SaveChangesAsync();
        test.Db.ChangeTracker.Clear();

        try
        {
            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await service.SubmitAsync(request));

            var notification = await test.Db
                .AccountSecurityNotifications
                .SingleAsync(item =>
                    item.UserId == user.Id &&
                    item.Type ==
                        AccountSecurityNotificationType.AlreadyRegistered);

            var previousTime =
                DateTime.UtcNow.AddHours(-elapsedHours);

            notification.CreatedAt = previousTime;
            notification.NextAttemptAt = previousTime;
            notification.DeliveredAt = delayedDelivery
                ? DateTime.UtcNow
                : previousTime;
            notification.Status =
                AccountSecurityNotificationStatus.Delivered;
            notification.AttemptCount = 1;

            await test.Db.SaveChangesAsync();
            test.Db.ChangeTracker.Clear();

            Assert.Equal(
                AccountRegistrationSubmissionStatus.Accepted,
                await service.SubmitAsync(request));

            Assert.Equal(
                expectedCount,
                await test.Db.AccountSecurityNotifications
                    .CountAsync(item =>
                        item.UserId == user.Id &&
                        item.Type ==
                            AccountSecurityNotificationType.AlreadyRegistered));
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