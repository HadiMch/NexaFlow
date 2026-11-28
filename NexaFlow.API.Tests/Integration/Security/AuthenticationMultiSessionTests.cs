
using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationMultiSessionTests
{
    [Fact]
    public async Task Logout_RevokesCurrentCookieAndPreservesOtherSessions()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("multi-session");

        // First authentication session.
        var firstCsrf = await fixture.GetCsrfAsync();

        using var firstLogin = await fixture.LoginAsync(
            firstCsrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstCookie = ExtractAuthCookie(firstLogin);

        // Second authentication session for the same account.
        var secondCsrf = await fixture.GetCsrfAsync();

        using var secondLogin = await fixture.LoginAsync(
            secondCsrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);

        var secondCookie = ExtractAuthCookie(secondLogin);

        using var replayClient = fixture.CreateCookieReplayClient();

        // Both issued cookies must authenticate before logout.
        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, firstCookie));

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, secondCookie));

        // Logout revokes only the current authentication session.
        var logoutCsrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            logoutCsrf);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        // The independent session must remain authenticated.
        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, firstCookie));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replayClient, secondCookie));
    }

    private static string ExtractAuthCookie(
        HttpResponseMessage response)
    {
        return response.Headers
            .GetValues("Set-Cookie")
            .Single(cookie => cookie.StartsWith(
                "__Host-NexaFlow.Auth=",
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

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            cookie);

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }
}
