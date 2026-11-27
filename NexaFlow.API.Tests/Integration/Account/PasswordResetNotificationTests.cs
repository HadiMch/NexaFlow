using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetNotificationTests
{
    [Fact]
    public async Task SuccessfulReset_PersistsOnePendingNotification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-reset-notification");

        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token));

        Assert.True(result.Succeeded);

        fixture.Db.ChangeTracker.Clear();

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(
            AccountSecurityNotificationType.PasswordReset,
            notification.Type);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(request.Id, notification.EventId);
        Assert.Equal(request.OriginalEmail, notification.RecipientEmail);
        Assert.Equal(0, notification.AttemptCount);
        Assert.Equal(notification.CreatedAt, notification.NextAttemptAt);

        Assert.Null(notification.LeaseId);
        Assert.Null(notification.LeaseExpiresAt);
        Assert.Null(notification.DeliveredAt);
        Assert.Null(notification.FailedAt);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task InvalidToken_DoesNotCreateNotification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-reset-invalid-notification");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, _) =
            await CreatePersistedRequestAsync(fixture, user);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(request.Id, "invalid-token"));

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidVerification,
            result.Status);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task ReplayedReset_DoesNotCreateDuplicateNotification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-reset-replay-notification");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        var dto = CreateDto(request.Id, token);

        Assert.True((await ConfirmAsync(fixture, dto)).Succeeded);

        var notificationId = await fixture.Db.AccountSecurityNotifications
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .Select(item => item.Id)
            .SingleAsync();

        var replay = await ConfirmAsync(fixture, dto);

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidVerification,
            replay.Status);

        fixture.Db.ChangeTracker.Clear();

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(notificationId, notification.Id);
        Assert.Equal(request.Id, notification.EventId);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
