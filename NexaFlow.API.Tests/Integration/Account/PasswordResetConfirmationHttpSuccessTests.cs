using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpSuccessTests
{
    [Fact]
    public async Task AnonymousConfirmation_ResetsPasswordAndQueuesNotification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-success");

        var originalEmail = user.Email;
        var originalStamp = user.SecurityStamp;
        var originalHash = user.PasswordHash;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var response = await ConfirmHttpAsync(
            fixture, request.Id, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var body = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(body);

        Assert.True(json.RootElement
            .GetProperty("requiresReauthentication")
            .GetBoolean());

        Assert.DoesNotContain(token, body);
        Assert.DoesNotContain(NewPassword, body);
        Assert.DoesNotContain(request.TokenHash, body);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalEmail, account.Email);
        Assert.True(account.EmailConfirmed);
        Assert.NotEqual(originalStamp, account.SecurityStamp);
        Assert.NotEqual(originalHash, account.PasswordHash);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.NotNull(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        var notification = Assert.Single(
            await fixture.Db.AccountSecurityNotifications
                .AsNoTracking()
                .Where(item => item.UserId == user.Id)
                .ToListAsync());

        Assert.Equal(request.Id, notification.EventId);

        Assert.Equal(
            AccountSecurityNotificationType.PasswordReset,
            notification.Type);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(originalEmail, notification.RecipientEmail);
        Assert.Equal(0, notification.AttemptCount);

        Assert.Empty(fixture.EmailSender.Messages);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task SuccessfulConfirmation_OnlyNewPasswordCanAuthenticate()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-login");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var confirmed = await ConfirmHttpAsync(
            fixture, request.Id, token);

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        var csrf = await fixture.GetCsrfAsync();

        using var oldLogin = await fixture.LoginAsync(
            csrf,
            user.Email!,
            AuthenticationTestFixture.Password);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldLogin.StatusCode);

        using var newLogin = await fixture.LoginAsync(
            csrf,
            user.Email!,
            NewPassword);

        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
