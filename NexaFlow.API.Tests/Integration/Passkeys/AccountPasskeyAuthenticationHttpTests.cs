using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fido2NetLib;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Passkeys;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyAuthenticationHttpTests
{
    private static AuthenticatorAssertionRawResponse CreateResponse()
    {
        var credentialId = new byte[] { 1, 2, 3, 4 };

        return new AuthenticatorAssertionRawResponse
        {
            Type = Fido2NetLib.Objects.PublicKeyCredentialType.PublicKey,
            Id = Convert.ToBase64String(credentialId)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_'),
            RawId = credentialId,
            ClientExtensionResults =
                new Fido2NetLib.Objects.AuthenticationExtensionsClientOutputs(),
            Response = new AuthenticatorAssertionRawResponse.AssertionResponse
            {
                ClientDataJson = [1, 2, 3],
                AuthenticatorData = new byte[37],
                Signature = [4, 5, 6],
                UserHandle = Array.Empty<byte>()
            }
        };
    }

    private static AccountPasskeyAuthenticationRequest CreateRequest(
        Guid ceremonyId)
    {
        return new AccountPasskeyAuthenticationRequest
        {
            CeremonyId = ceremonyId,
            AssertionResponse = CreateResponse()
        };
    }

    private static void AssertNoStore(HttpResponseMessage response)
    {
        Assert.True(response.Headers.CacheControl?.NoStore == true);
    }

    private static async Task<HashSet<Guid>> GetSessionIdsAsync(
        AuthenticationTestFixture fixture)
    {
        return await fixture.Db.AccountSessions
            .AsNoTracking()
            .Select(session => session.Id)
            .ToHashSetAsync();
    }

    private static async Task AssertNoNewSessionsAsync(
        AuthenticationTestFixture fixture,
        HashSet<Guid> existingSessionIds)
    {
        var currentSessionIds = await GetSessionIdsAsync(fixture);

        Assert.Empty(
            currentSessionIds.Except(existingSessionIds));
    }

    [Fact]
    public async Task Begin_RequiresCsrfToken()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/passkeys/options");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        AssertNoStore(response);
    }

    [Fact]
    public async Task Begin_IssuesAuthenticationCeremonyAndNoStoreResponse()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/options",
            csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertNoStore(response);

        var body = await response.Content.ReadFromJsonAsync<BeginResponse>();

        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.CeremonyId);

        var challenge = body.PublicKey.GetProperty("challenge").GetString();

        Assert.False(string.IsNullOrWhiteSpace(challenge));

        var ceremony = await fixture.Db.Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == body.CeremonyId);

        Assert.Equal(
            AccountPasskeyCeremonyPurpose.Authentication,
            ceremony.Purpose);

        Assert.False(ceremony.RememberMe);
        Assert.Null(ceremony.ConsumedAt);
        Assert.True(ceremony.ExpiresAt > DateTimeOffset.UtcNow);

        Assert.Equal(
            AccountPasskeyChallenge.HashFromOptions(ceremony.OptionsJson),
            ceremony.ChallengeHash);
    }

    [Fact]
    public async Task Begin_WhenPasskeysDisabled_ReturnsNotFound()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: false);

        await fixture.AssertDatabaseReadyAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/options",
            csrf);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertNoStore(response);
    }

    [Fact]
    public async Task Complete_RequiresCsrfToken()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var existingSessionIds = await GetSessionIdsAsync(fixture);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/passkeys/complete")
        {
            Content = JsonContent.Create(
                CreateRequest(Guid.NewGuid()))
        };

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await AssertNoNewSessionsAsync(fixture, existingSessionIds);
    }

    [Fact]
    public async Task Complete_UnknownCeremony_ReturnsGenericUnauthorized()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var existingSessionIds = await GetSessionIdsAsync(fixture);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/complete",
            csrf,
            CreateRequest(Guid.NewGuid()));

        Assert.True(
    response.StatusCode == HttpStatusCode.Unauthorized,
    $"Expected Unauthorized but received {(int)response.StatusCode} ({response.StatusCode}). Response: {await response.Content.ReadAsStringAsync()}");
        AssertNoStore(response);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("passkey_authentication_failed", body);

        await AssertNoNewSessionsAsync(fixture, existingSessionIds);
    }

    [Fact]
    public async Task Complete_EmptyCeremonyIdentifier_ReturnsBadRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var existingSessionIds = await GetSessionIdsAsync(fixture);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/complete",
            csrf,
            CreateRequest(Guid.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertNoStore(response);

        await AssertNoNewSessionsAsync(fixture, existingSessionIds);
    }

    private sealed record BeginResponse(
        Guid CeremonyId,
        JsonElement PublicKey);

    [Fact]
    public async Task Begin_InvalidPersistencePreference_DoesNotCreateCeremony()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var before = await fixture.Db.Set<AccountPasskeyCeremony>()
            .CountAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/options",
            csrf,
            new { RememberMe = "invalid" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var after = await fixture.Db.Set<AccountPasskeyCeremony>()
            .CountAsync();

        Assert.Equal(before, after);
    }
}