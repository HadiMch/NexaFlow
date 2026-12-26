using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Services.ExternalAuthentication;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class ExternalAuthenticationMfaChallengeEndpointTests
{
    [Fact]
    public async Task Exchange_ReturnsChallengeAndDeletesHandoffCookie()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var user = await fixture.CreateUserAsync(
            "external-handoff-" + Guid.NewGuid().ToString("N"));

        var session =
            await AccountMfaTestHelper.CreateSessionAsync(fixture, user);

        await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var issuance = scope.ServiceProvider
            .GetRequiredService<AccountMfaChallengeIssuanceService>();

        var issued = await issuance.IssueAfterExternalAuthenticationAsync(
            user.Id, false, CancellationToken.None);

        Assert.Equal(AccountMfaOperationStatus.Success, issued.Status);
        Assert.NotNull(issued.Value);

        var token = issued.Value!.ChallengeToken;

        using var client = fixture.CreateCookieReplayClient();

        client.DefaultRequestHeaders.Add(
            "Cookie",
            $"{ExternalAuthenticationMfaCookie.Name}={token}");

        using var response = await client.GetAsync(
            "/api/auth/mfa/external-challenge");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var result = await response.Content
            .ReadFromJsonAsync<ExternalMfaChallengeResponse>();

        Assert.NotNull(result);
        Assert.Equal(token, result.ChallengeToken);
        Assert.True(result.RequiresMfa);
        var persistedExpiry = await fixture.Db.AccountMfaChallenges
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .Select(item => item.ExpiresAt)
            .SingleAsync();

        Assert.Equal(persistedExpiry, result.ExpiresAt);

        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            value => value.Contains(
                ExternalAuthenticationMfaCookie.Name,
                StringComparison.Ordinal) &&
                value.Contains("expires=", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Exchange_RejectsMissingCookie()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        using var client = fixture.CreateCookieReplayClient();

        using var response = await client.GetAsync(
            "/api/auth/mfa/external-challenge");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Exchange_RejectsUnissuedChallenge()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        using var scope = fixture.CreateIndependentScope();

        var token = scope.ServiceProvider
            .GetRequiredService<AccountMfaChallengeTokenService>()
            .Generate();

        using var client = fixture.CreateCookieReplayClient();

        client.DefaultRequestHeaders.Add(
            "Cookie",
            $"{ExternalAuthenticationMfaCookie.Name}={token}");

        using var response = await client.GetAsync(
            "/api/auth/mfa/external-challenge");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    private sealed record ExternalMfaChallengeResponse(
        string ChallengeToken,
        bool RequiresMfa,
        DateTime ExpiresAt);
}
