using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiAccountLogoutTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Logout_RevokesOnlySelectedSession(
        bool sameAccount)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var first = await fixture.CreateUserAsync("multi-logout-a");

        var second = sameAccount
            ? first
            : await fixture.CreateUserAsync("multi-logout-b");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf,
            first.Email!);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstSession = fixture.SelectedSessionId!;

        fixture.ClearSessionSelection();

        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf,
            second.Email!);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondSession = fixture.SelectedSessionId!;

        Assert.NotEqual(firstSession, secondSession);

        fixture.SelectSession(firstSession);

        var logoutCsrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            logoutCsrf);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var deletedCookieName =
            "__Host-NexaFlow.Auth." + firstSession;

        var preservedCookieName =
            "__Host-NexaFlow.Auth." + secondSession;

        var cookies = logout.Headers
            .GetValues("Set-Cookie")
            .ToArray();

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(
                deletedCookieName + "=",
                StringComparison.Ordinal));

        Assert.DoesNotContain(
            cookies,
            cookie => cookie.StartsWith(
                preservedCookieName,
                StringComparison.Ordinal));

        using var rejected = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            rejected.StatusCode);

        fixture.SelectSession(secondSession);

        using var remaining = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, remaining.StatusCode);

        var account = await remaining.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(account);
        Assert.Equal(second.Id, account.Id);
        Assert.Equal(secondSession, account.SessionId);

        var firstId = Guid.ParseExact(firstSession, "N");
        var secondId = Guid.ParseExact(secondSession, "N");

        var revokedSession = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == firstId);

        var preservedSession = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.Id == secondId);

        Assert.NotNull(revokedSession.RevokedAt);
        Assert.Null(preservedSession.RevokedAt);
    }
}
