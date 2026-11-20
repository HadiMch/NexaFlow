
using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationCookieReplayTests
{
    [Fact]
    public async Task Logout_RejectsPreviouslyIssuedAuthenticationCookie()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("cookie-replay");

        var loginCsrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            loginCsrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Save the original authentication cookie.
        var authCookie = login.Headers
            .GetValues("Set-Cookie")
            .Single(cookie =>
                cookie.StartsWith(
                    "__Host-NexaFlow.Auth=",
                    StringComparison.Ordinal))
            .Split(';', 2)[0];

        using var replayClient = fixture.CreateCookieReplayClient();

        async Task<HttpStatusCode> ReplayAsync()
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "/api/auth/me");

            request.Headers.TryAddWithoutValidation(
                "Cookie",
                authCookie);

            using var response = await replayClient.SendAsync(request);

            return response.StatusCode;
        }

        // Verify the captured cookie is valid before logout.
        Assert.Equal(HttpStatusCode.OK, await ReplayAsync());

        var logoutCsrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            logoutCsrf);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        // Desired protection: a copied cookie must be rejected.
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync());

        // A fresh login must still work after session revocation.
        var newLoginCsrf = await fixture.GetCsrfAsync();

        using var newLogin = await fixture.LoginAsync(
            newLoginCsrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        // The new session is authenticated.
        using var newSession = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, newSession.StatusCode);

        // Reauthentication must not reactivate the old cookie.
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync());
    }
}