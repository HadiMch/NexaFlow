
using System.Net;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class AuthenticationAccountDeactivationTests
{
    [Fact]
    public async Task DeactivatingAccountAndUpdatingSecurityStamp_RevokesExistingSessions()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("account-deactivation");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // Capture the authentication cookie before deactivation.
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

        // The original cookie must initially be valid.
        Assert.Equal(HttpStatusCode.OK, await ReplayAsync());

        // Simulate the account deactivation operation.
        var deactivatedUser = await fixture.ReloadUserAsync(user.Id);

        deactivatedUser.IsActive = false;

        var updateResult = await fixture.Users.UpdateAsync(
            deactivatedUser);

        Assert.True(
            updateResult.Succeeded,
            string.Join(", ", updateResult.Errors.Select(e => e.Description)));

        // Revoke all existing authentication sessions.
        var stampResult = await fixture.Users.UpdateSecurityStampAsync(
            deactivatedUser);

        Assert.True(
            stampResult.Succeeded,
            string.Join(", ", stampResult.Errors.Select(e => e.Description)));

        // The previously captured cookie must now be rejected.
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync());

        // The original browser session must also be rejected.
        using var currentSession = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            currentSession.StatusCode);

        // The deactivated account cannot authenticate again.
        var newCsrf = await fixture.GetCsrfAsync();

        using var newLogin = await fixture.LoginAsync(
            newCsrf,
            user.Email!);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            newLogin.StatusCode);
    }
}
