using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountPasswordTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordNotificationTests
{
    [Fact]
    public async Task SuccessfulChange_PersistsOnePendingNotification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-change-notification");

        var originalStamp = user.SecurityStamp;
        var originalEmail = user.Email;

        var result = await CreateService(fixture)
            .ChangePasswordAsync(user, CreateRequest());

        Assert.True(result.Succeeded);

        fixture.Db.ChangeTracker.Clear();

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(
            AccountSecurityNotificationType.PasswordChanged,
            notification.Type);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.NotEqual(Guid.Empty, notification.EventId);
        Assert.Equal(originalEmail, notification.RecipientEmail);
        Assert.Equal(0, notification.AttemptCount);
        Assert.Equal(notification.CreatedAt, notification.NextAttemptAt);

        Assert.Null(notification.LeaseId);
        Assert.Null(notification.LeaseExpiresAt);
        Assert.Null(notification.DeliveredAt);
        Assert.Null(notification.FailedAt);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Theory]
    [InlineData("wrong-password")]
    [InlineData("unchanged")]
    [InlineData("invalid-policy")]
    public async Task RejectedChange_DoesNotCreateNotification(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-change-notification-rejection");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var request = scenario switch
        {
            "wrong-password" => CreateRequest(
                currentPassword: "IncorrectPassword!2026"),

            "unchanged" => CreateRequest(
                newPassword: AuthenticationTestFixture.Password),

            "invalid-policy" => CreateRequest(
                newPassword: "aaaaaaaaaaaaaaaa"),

            _ => throw new ArgumentOutOfRangeException(
                nameof(scenario))
        };

        var result = await CreateService(fixture)
            .ChangePasswordAsync(user, request);

        Assert.False(result.Succeeded);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
