using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

internal static class AccountMfaHttpTestHelper
{
    internal static async Task<AccountMfaChallengeResult>
        IssueAsync(
            AuthenticationTestFixture fixture,
            string email)
    {
        fixture.ClearSessionSelection();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.LoginAsync(
            csrf, email);

        Assert.Equal(
            HttpStatusCode.Accepted,
            response.StatusCode);

        var challenge = await response.Content
            .ReadFromJsonAsync<AccountMfaChallengeResult>();

        Assert.NotNull(challenge);
        Assert.True(challenge.RequiresMfa);

        Assert.Equal(43, challenge.ChallengeToken.Length);

        return challenge;
    }

    internal static async Task<HttpResponseMessage> CompleteAsync(
        AuthenticationTestFixture fixture,
        string challengeToken,
        string code,
        bool recovery = true)
    {
        var csrf = await fixture.GetCsrfAsync();

        return await fixture.PostWithCsrfAsync(
            "/api/auth/mfa/complete",
            csrf,
            new
            {
                ChallengeToken = challengeToken,
                Code = code,
                UseRecoveryCode = recovery
            });
    }

    internal static async Task<AuthenticatedUserDto>
        CompleteAndSelectAsync(
            AuthenticationTestFixture fixture,
            string challengeToken,
            string recoveryCode)
    {
        using var response = await CompleteAsync(
            fixture,
            challengeToken,
            recoveryCode);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var user = await response.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(user);

        fixture.SelectSession(user.SessionId);

        return user;
    }

    internal static void AssertNoAuthenticationCookie(
        HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues(
            "Set-Cookie", out var cookies))
        {
            Assert.DoesNotContain(
                cookies,
                cookie => cookie.StartsWith(
                    "__Host-NexaFlow.Auth",
                    StringComparison.Ordinal));
        }
    }
}
