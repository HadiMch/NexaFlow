using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

internal static class AccountMfaNotificationAssertions
{
    public static async Task AssertCreatedAsync(
        AuthenticationTestFixture fixture,
        string userId,
        string email,
        AccountSecurityEventType eventType,
        AccountSecurityNotificationType notificationType)
    {
        var securityEvent =
            await fixture.Db.AccountSecurityEvents
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == userId &&
                    item.Type == eventType);

        var notification =
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == userId &&
                    item.Type == notificationType);

        Assert.Equal(securityEvent.Id, notification.EventId);
        Assert.Equal(email, notification.RecipientEmail);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(0, notification.AttemptCount);
        Assert.Null(notification.DeliveredAt);
        Assert.Null(notification.FailedAt);

        Assert.True(
            notification.NextAttemptAt >=
            notification.CreatedAt);
    }
}
