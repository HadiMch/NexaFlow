using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeConfirmationHttpTests
{
    [Fact]
    public async Task ValidConfirmation_UpdatesIdentityAndQueuesNotification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-confirmation");

        var originalEmail = user.Email;
        var originalStamp = user.SecurityStamp;
        var originalPassword = user.PasswordHash;
        var newEmail = CreateEmail();

        var csrf = await LoginAsync(fixture, user.Email!);

        using var requested = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(newEmail));

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);

        var verification = ReadVerification(fixture);

        using var response = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = verification.RequestId.ToString(),
                verification.Token
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var body = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(body);

        Assert.True(json.RootElement
            .GetProperty("requiresReauthentication")
            .GetBoolean());

        Assert.DoesNotContain(verification.Token, body);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(newEmail, stored.Email);
        Assert.Equal(newEmail, stored.UserName);
        Assert.True(stored.EmailConfirmed);
        Assert.Equal(originalPassword, stored.PasswordHash);
        Assert.NotEqual(originalStamp, stored.SecurityStamp);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == verification.RequestId);

        Assert.NotNull(pending.ConsumedAt);

        var notification = await fixture.Db
            .AccountSecurityNotifications
            .AsNoTracking()
            .SingleAsync(item =>
                item.EventId == verification.RequestId);

        Assert.Equal(user.Id, notification.UserId);
        Assert.Equal(originalEmail, notification.RecipientEmail);

        Assert.Equal(
            AccountSecurityNotificationStatus.Pending,
            notification.Status);

        Assert.Equal(
            AccountSecurityNotificationType.EmailChanged,
            notification.Type);

        Assert.Equal(0, notification.AttemptCount);

        // Only the verification email is sent directly.
        Assert.Single(fixture.EmailSender.Messages);

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task SuccessfulConfirmation_AllowsLoginWithNewEmailOnly()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-new-login");

        var originalEmail = user.Email!;
        var newEmail = CreateEmail();

        var csrf = await LoginAsync(fixture, originalEmail);

        using var requested = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(newEmail));

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);

        var verification = ReadVerification(fixture);

        using var confirmed = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = verification.RequestId.ToString(),
                verification.Token
            });

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        var oldLoginCsrf = await fixture.GetCsrfAsync();

        using var oldLogin = await fixture.LoginAsync(
            oldLoginCsrf, originalEmail);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldLogin.StatusCode);

        var newLoginCsrf = await fixture.GetCsrfAsync();

        using var newLogin = await fixture.LoginAsync(
            newLoginCsrf, newEmail);

        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
