using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaPersistentLoginTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task MfaLogin_PreservesOriginalPersistencePreference(
        bool? rememberMe,
        bool expectedPersistent)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-persistent");

        var initialSession = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, initialSession);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!, rememberMe: rememberMe);

        Assert.Equal(HttpStatusCode.Accepted, login.StatusCode);

        AccountMfaHttpTestHelper.AssertNoAuthenticationCookie(login);

        using var body = JsonDocument.Parse(
            await login.Content.ReadAsStringAsync());

        var challengeToken = body.RootElement
            .GetProperty("challengeToken").GetString()!;

        var challenge = await fixture.Db.AccountMfaChallenges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(expectedPersistent, challenge.RememberMe);

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        using var completed = await AccountMfaHttpTestHelper
            .CompleteAsync(
                fixture,
                challengeToken,
                enrollment.RecoveryCodes[0]);

        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id &&
                item.RevokedAt == null);

        Assert.Equal(expectedPersistent, session.IsPersistent);

        Assert.Equal(
            expectedPersistent
                ? TimeSpan.FromDays(30)
                : TimeSpan.FromHours(8),
            session.ExpiresAt - session.CreatedAt);

        var cookies = completed.Headers.GetValues("Set-Cookie")
            .Where(value => value.StartsWith(
                "__Host-NexaFlow.Auth.",
                StringComparison.Ordinal))
            .Select(value => SetCookieHeaderValue.Parse(value))
            .ToArray();

        Assert.NotEmpty(cookies);

        foreach (var cookie in cookies)
        {
            Assert.Equal(expectedPersistent, cookie.Expires.HasValue);
            Assert.True(cookie.HttpOnly);
            Assert.True(cookie.Secure);
            Assert.Equal(SameSiteMode.Lax, cookie.SameSite);
        }
    }
}
