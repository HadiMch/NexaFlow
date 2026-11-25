using System.Net;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordSessionTests
{
    private const string Endpoint =
        "/api/account/change-password";

    private const string NewPassword =
        "NexaFlowChanged!2026SecurePassword";

    [Fact]
    public async Task PasswordChange_RevokesAllExistingSessions()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-multi-session");

        var firstCsrf = await fixture.GetCsrfAsync();

        using var firstLogin =
            await fixture.LoginAsync(
                firstCsrf,
                user.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            firstLogin.StatusCode);

        var firstCookie = ExtractAuthCookie(firstLogin);

        var secondCsrf = await fixture.GetCsrfAsync();

        using var secondLogin =
            await fixture.LoginAsync(
                secondCsrf,
                user.Email!);

        Assert.Equal(
            HttpStatusCode.OK,
            secondLogin.StatusCode);

        var secondCookie = ExtractAuthCookie(secondLogin);

        using var replayClient =
            fixture.CreateCookieReplayClient();

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, firstCookie));

        Assert.Equal(
            HttpStatusCode.OK,
            await ReplayAsync(replayClient, secondCookie));

        var changeCsrf = await fixture.GetCsrfAsync();

        using var change =
            await fixture.PostWithCsrfAsync(
                Endpoint,
                changeCsrf,
                new
                {
                    CurrentPassword =
                        AuthenticationTestFixture.Password,
                    NewPassword,
                    ConfirmNewPassword = NewPassword
                });

        Assert.Equal(
            HttpStatusCode.NoContent,
            change.StatusCode);

        using var currentSession =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            currentSession.StatusCode);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replayClient, firstCookie));

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            await ReplayAsync(replayClient, secondCookie));

        // The old password must no longer authenticate.
        var oldPasswordCsrf =
            await fixture.GetCsrfAsync();

        using var oldPasswordLogin =
            await fixture.LoginAsync(
                oldPasswordCsrf,
                user.Email!,
                AuthenticationTestFixture.Password);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            oldPasswordLogin.StatusCode);

        // The new password must establish a fresh session.
        var newPasswordCsrf =
            await fixture.GetCsrfAsync();

        using var newPasswordLogin =
            await fixture.LoginAsync(
                newPasswordCsrf,
                user.Email!,
                NewPassword);

        Assert.Equal(
            HttpStatusCode.OK,
            newPasswordLogin.StatusCode);

        using var newSession =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            newSession.StatusCode);

        // A fresh login must not reactivate old cookies.
        Assert.Equal(
            HttpStatusCode.Unauthorized,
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

        using var response =
            await client.SendAsync(request);

        return response.StatusCode;
    }
}