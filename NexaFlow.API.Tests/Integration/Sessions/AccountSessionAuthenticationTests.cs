using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Sessions;

public sealed class AccountSessionAuthenticationTests
{
    [Fact]
    public async Task Logout_PreservesOtherSessionsOfSameAccount()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("logout-isolation");

        var csrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstCookie = ExtractCookie(firstLogin);

        csrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondCookie = ExtractCookie(secondLogin);

        Assert.NotEqual(firstCookie, secondCookie);

        using var replayClient = fixture.CreateCookieReplayClient();

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, firstCookie));

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, secondCookie));

        csrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            csrf);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, firstCookie));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replayClient, secondCookie));
    }

    [Fact]
    public async Task SecurityStampRotation_StillInvalidatesAllCookies()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("session-stamp");

        var csrf = await fixture.GetCsrfAsync();

        using var first = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var second = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        using var replayClient = fixture.CreateCookieReplayClient();

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, ExtractCookie(first)));

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, ExtractCookie(second)));

        var account = await fixture.ReloadUserAsync(user.Id);

        var result = await fixture.Users.UpdateSecurityStampAsync(account);

        Assert.True(result.Succeeded);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replayClient, ExtractCookie(first)));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replayClient, ExtractCookie(second)));
    }

    [Fact]
    public async Task Login_PersistsSessionForAuthenticatedAccount()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("login-session");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Null(session.RevokedAt);
        Assert.True(session.ExpiresAt > DateTime.UtcNow);
    }

    private static string ExtractCookie(HttpResponseMessage response)
    {
        return response.Headers.GetValues("Set-Cookie")
            .Single(cookie => cookie.StartsWith(
                "__Host-NexaFlow.Auth.",
                StringComparison.Ordinal))
            .Split(';', 2)[0];
    }

    private static async Task<HttpStatusCode> ReplayAsync(
        HttpClient client,
        string cookie)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/auth/me");

        AuthenticationCookieReplayHelper.Attach(request.Headers, cookie);

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }
}
