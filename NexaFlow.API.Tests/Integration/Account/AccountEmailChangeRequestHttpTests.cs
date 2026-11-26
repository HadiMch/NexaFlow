using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeRequestHttpTests
{
    [Fact]
    public async Task ValidRequest_ReturnsAcceptedAndSendsVerification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-success");

        var originalEmail = user.Email;
        var newEmail = CreateEmail();

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(newEmail));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var message = Assert.Single(
            fixture.EmailSender.Messages);

        Assert.Equal(newEmail, message.ToAddress);

        var verification = ReadVerification(fixture);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(verification.RequestId, pending.Id);
        Assert.Equal(newEmail, pending.NewEmail);
        Assert.Equal(originalEmail, pending.OriginalEmail);

        var body = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(body);

        Assert.True(json.RootElement.TryGetProperty(
            "expiresAt", out var expiration));

        Assert.Equal(
            pending.ExpiresAt,
            expiration.GetDateTime(),
            TimeSpan.FromMilliseconds(1));

        Assert.DoesNotContain(verification.Token, body);
        Assert.DoesNotContain(pending.TokenHash, body);
        Assert.DoesNotContain(
            AuthenticationTestFixture.Password, body);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalEmail, stored.Email);

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task IncorrectPassword_ReturnsBadRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-password");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(
                CreateEmail(),
                "IncorrectPassword!2026"));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == user.Id));

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(1, stored.AccessFailedCount);
        Assert.Equal(user.Email, stored.Email);
    }

    [Fact]
    public async Task ExistingEmail_ReturnsConflict()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-owner");

        var other = await fixture.CreateUserAsync(
            "email-http-existing");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(other.Email!));

        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task DeliveryFailure_ReturnsServiceUnavailable()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-delivery");

        var csrf = await LoginAsync(fixture, user.Email!);

        fixture.EmailSender.FailDelivery = true;

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(CreateEmail()));

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotNull(pending.CancelledAt);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(user.Email, stored.Email);
    }
}
