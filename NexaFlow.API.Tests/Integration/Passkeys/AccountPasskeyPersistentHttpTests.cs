using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fido2NetLib;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyPersistentHttpTests
{
    private sealed class TestVerifier
        : IAccountPasskeyAssertionVerifier
    {
        public Task<uint> VerifyAsync(
            AuthenticatorAssertionRawResponse response,
            AssertionOptions options,
            AccountPasskey passkey,
            byte[] expectedUserHandle,
            CancellationToken ct)
        {
            return Task.FromResult(6u);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Complete_UsesOriginalCeremonyPreference(
        bool rememberMe,
        bool completionPreference)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true,
            enableAccountPasskeys: true,
            passkeyAssertionVerifier: new TestVerifier());

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "passkey-persistent-http");

        var credentialId = Guid.NewGuid().ToByteArray();

        fixture.Db.AccountPasskeys.Add(new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CredentialId = credentialId,
            PublicKey = [1, 2, 3, 4],
            SignatureCounter = 5,
            AaGuid = Guid.NewGuid(),
            Name = "Persistence test credential",
            Transports = "[]",
            CreatedAt = DateTimeOffset.UtcNow
        });

        await fixture.Db.SaveChangesAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var begin = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/options",
            csrf,
            new { RememberMe = rememberMe });

        Assert.Equal(HttpStatusCode.OK, begin.StatusCode);

        using var document = JsonDocument.Parse(
            await begin.Content.ReadAsStringAsync());

        var ceremonyId = document.RootElement
            .GetProperty("ceremonyId").GetGuid();

        var authenticatorData = new byte[37];
        authenticatorData[32] = 0x05;

        var assertionResponse = new AuthenticatorAssertionRawResponse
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
                AuthenticatorData = authenticatorData,
                Signature = [4, 5, 6],
                UserHandle = Array.Empty<byte>()
            }
        };

        using var complete = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/complete",
            csrf,
            new
            {
                CeremonyId = ceremonyId,
                AssertionResponse = assertionResponse,
                RememberMe = completionPreference
            });

        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);

        var authenticated = await complete.Content
            .ReadFromJsonAsync<AuthenticatedUserDto>();

        Assert.NotNull(authenticated);
        Assert.Equal(user.Id, authenticated.Id);

        var sessionId = Guid.Parse(authenticated.SessionId);

        var session = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(x => x.Id == sessionId);

        Assert.Equal(rememberMe, session.IsPersistent);

        Assert.Equal(
            AccountSessionAuthentication.GetLifetime(rememberMe),
            session.ExpiresAt - session.CreatedAt);

        var cookie = Assert.Single(
            complete.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(
                "__Host-NexaFlow.Auth." + authenticated.SessionId + "=",
                StringComparison.Ordinal));

        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(
            rememberMe,
            cookie.Contains("expires=", StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            "domain=", cookie, StringComparison.OrdinalIgnoreCase);

        Assert.True(complete.Headers.CacheControl?.NoStore == true);
    }
}
