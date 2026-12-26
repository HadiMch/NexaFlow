using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Fido2NetLib;
using Fido2NetLib.Objects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Passkeys;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class Fido2AccountPasskeyAssertionVerifierTests
{
    private sealed class CryptoFixture : IDisposable
    {
        public ECDsa Key { get; } =
            ECDsa.Create(ECCurve.NamedCurves.nistP256);

        public string RpId { get; }
        public string Origin { get; }
        public byte[] Challenge { get; } =
            RandomNumberGenerator.GetBytes(32);
        public byte[] CredentialId { get; } =
            RandomNumberGenerator.GetBytes(32);
        public byte[] UserHandle { get; } =
            RandomNumberGenerator.GetBytes(32);

        public AccountPasskey Passkey { get; }
        public AssertionOptions Options { get; }

        public CryptoFixture(AccountPasskeyOptions configuration)
        {
            RpId = configuration.ServerDomain;
            Origin = configuration.Origins.First();

            Passkey = new AccountPasskey
            {
                Id = Guid.NewGuid(),
                UserId = "fido2-cryptographic-test",
                CredentialId = CredentialId,
                PublicKey = new CredentialPublicKey(
                    Key,
                    COSE.Algorithm.ES256).GetBytes(),
                SignatureCounter = 5,
                AaGuid = Guid.Empty,
                Name = "Cryptographic test credential",
                Transports = "[]",
                BackupEligible = false,
                BackupState = false,
                CreatedAt = DateTimeOffset.UtcNow
            };

            Options = new AssertionOptions
            {
                Challenge = Challenge,
                RpId = RpId,
                UserVerification = UserVerificationRequirement.Required
            };
        }

        public void Dispose() => Key.Dispose();
    }

    private static string EncodeBase64Url(byte[] value) =>
        Convert.ToBase64String(value)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static AuthenticatorAssertionRawResponse CreateAssertion(
        CryptoFixture fixture,
        byte[]? clientChallenge = null,
        string? origin = null,
        string? authenticatorRpId = null,
        uint signCount = 6,
        bool corruptSignature = false)
    {
        var clientData = JsonSerializer.SerializeToUtf8Bytes(
            new Dictionary<string, object?>
            {
                ["type"] = "webauthn.get",
                ["challenge"] = EncodeBase64Url(
                    clientChallenge ?? fixture.Challenge),
                ["origin"] = origin ?? fixture.Origin,
                ["crossOrigin"] = false
            });

        var authenticatorData = new byte[37];

        SHA256.HashData(
            Encoding.UTF8.GetBytes(
                authenticatorRpId ?? fixture.RpId))
            .CopyTo(authenticatorData, 0);

        // UP + UV
        authenticatorData[32] = 0x05;

        BinaryPrimitives.WriteUInt32BigEndian(
            authenticatorData.AsSpan(33, 4),
            signCount);

        var clientDataHash = SHA256.HashData(clientData);
        var signedData = new byte[
            authenticatorData.Length + clientDataHash.Length];

        Buffer.BlockCopy(
            authenticatorData, 0,
            signedData, 0,
            authenticatorData.Length);

        Buffer.BlockCopy(
            clientDataHash, 0,
            signedData, authenticatorData.Length,
            clientDataHash.Length);

        var signature = fixture.Key.SignData(
            signedData,
            HashAlgorithmName.SHA256,
            DSASignatureFormat.Rfc3279DerSequence);

        if (corruptSignature)
        {
            if (signature.Length < 8)
                throw new InvalidOperationException(
                    "Generated ECDSA signature is unexpectedly short.");

            // Preserve DER structure; alter the final byte of S.
            signature[^1] ^= 0x01;
        }

        return new AuthenticatorAssertionRawResponse
        {
            Type = PublicKeyCredentialType.PublicKey,
            Id = EncodeBase64Url(fixture.CredentialId),
            RawId = fixture.CredentialId,
            Response = new AuthenticatorAssertionRawResponse.AssertionResponse
            {
                ClientDataJson = clientData,
                AuthenticatorData = authenticatorData,
                Signature = signature,
                UserHandle = fixture.UserHandle
            }
        };
    }

    private static async Task<(Fido2AccountPasskeyAssertionVerifier Verifier,
        CryptoFixture Crypto, AuthenticationTestFixture App,
        IServiceScope Scope)> CreateContextAsync()
    {
        var app = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await app.AssertDatabaseReadyAsync();

        var scope = app.CreateIndependentScope();

        var provider = scope.ServiceProvider;

        var fido2 = provider.GetRequiredService<IFido2>();
        var configuration = provider
            .GetRequiredService<IOptions<AccountPasskeyOptions>>()
            .Value;

        Assert.Equal("localhost", configuration.ServerDomain);
        Assert.Contains("https://localhost", configuration.Origins);

        var crypto = new CryptoFixture(configuration);

        return (
            new Fido2AccountPasskeyAssertionVerifier(fido2),
            crypto,
            app,
            scope);
    }

    [Fact]
    public async Task VerifyAsync_ValidEcdsaAssertion_AcceptsSignature()
    {
        var context = await CreateContextAsync();

        await using var app = context.App;
        using var scope = context.Scope;
        using var crypto = context.Crypto;

        var response = CreateAssertion(crypto);

        using var clientDataDocument =
            JsonDocument.Parse(response.Response.ClientDataJson);

        var clientDataRoot = clientDataDocument.RootElement;

        Assert.Equal(
            "webauthn.get",
            clientDataRoot.GetProperty("type").GetString());

        Assert.Equal(
            crypto.Origin,
            clientDataRoot.GetProperty("origin").GetString());

        Assert.Equal(
            EncodeBase64Url(crypto.Challenge),
            clientDataRoot.GetProperty("challenge").GetString());

        var result = await context.Verifier.VerifyAsync(
            response,
            crypto.Options,
            crypto.Passkey,
            crypto.UserHandle,
            CancellationToken.None);

        Assert.Equal(6u, result);
    }

    [Fact]
    public async Task VerifyAsync_InvalidSignature_RejectsAssertion()
    {
        var context = await CreateContextAsync();

        await using var app = context.App;
        using var scope = context.Scope;
        using var crypto = context.Crypto;

        var response = CreateAssertion(
            crypto,
            corruptSignature: true);

        await Assert.ThrowsAnyAsync<Exception>(() =>
            context.Verifier.VerifyAsync(
                response,
                crypto.Options,
                crypto.Passkey,
                crypto.UserHandle,
                CancellationToken.None));
    }

    [Fact]
    public async Task VerifyAsync_TamperedChallenge_RejectsAssertion()
    {
        var context = await CreateContextAsync();

        await using var app = context.App;
        using var scope = context.Scope;
        using var crypto = context.Crypto;

        var incorrectChallenge =
            RandomNumberGenerator.GetBytes(32);

        var response = CreateAssertion(
            crypto,
            clientChallenge: incorrectChallenge);

        await Assert.ThrowsAnyAsync<Exception>(() =>
            context.Verifier.VerifyAsync(
                response,
                crypto.Options,
                crypto.Passkey,
                crypto.UserHandle,
                CancellationToken.None));
    }

    [Fact]
    public async Task VerifyAsync_UntrustedOrigin_RejectsAssertion()
    {
        var context = await CreateContextAsync();

        await using var app = context.App;
        using var scope = context.Scope;
        using var crypto = context.Crypto;

        var response = CreateAssertion(
            crypto,
            origin: "https://attacker.invalid");

        await Assert.ThrowsAnyAsync<Exception>(() =>
            context.Verifier.VerifyAsync(
                response,
                crypto.Options,
                crypto.Passkey,
                crypto.UserHandle,
                CancellationToken.None));
    }

    [Fact]
    public async Task VerifyAsync_WrongRpIdHash_RejectsAssertion()
    {
        var context = await CreateContextAsync();

        await using var app = context.App;
        using var scope = context.Scope;
        using var crypto = context.Crypto;

        var response = CreateAssertion(
            crypto,
            authenticatorRpId: "attacker.invalid");

        await Assert.ThrowsAnyAsync<Exception>(() =>
            context.Verifier.VerifyAsync(
                response,
                crypto.Options,
                crypto.Passkey,
                crypto.UserHandle,
                CancellationToken.None));
    }

    [Fact]
    public async Task VerifyAsync_ReplayedSignatureCounter_RejectsAssertion()
    {
        var context = await CreateContextAsync();

        await using var app = context.App;
        using var scope = context.Scope;
        using var crypto = context.Crypto;

        crypto.Passkey.SignatureCounter = 6;

        var response = CreateAssertion(crypto, signCount: 6);

        await Assert.ThrowsAnyAsync<Exception>(() =>
            context.Verifier.VerifyAsync(
                response,
                crypto.Options,
                crypto.Passkey,
                crypto.UserHandle,
                CancellationToken.None));
    }
}