using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography.X509Certificates;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed partial class WorkspaceInvitationCertificateRotationTests
    : IDisposable
{
    private const string Password =
        "SyntheticRotationTestPassword!";

    private readonly string root = Path.Combine(
        Path.GetTempPath(),
        $"nexaflow-rotation-{Guid.NewGuid():N}");

    private string CreateCertificate(string name)
    {
        Directory.CreateDirectory(root);

        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            $"CN=NexaFlow {name}",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(30));

        var path = Path.Combine(root, $"{name}.pfx");

        File.WriteAllBytes(
            path,
            certificate.Export(X509ContentType.Pfx, Password));

        return path;
    }

    private static WorkspaceInvitationKeyProvider CreateProvider(
        WorkspaceInvitationKeyOptions options)
    {
        return new WorkspaceInvitationKeyProviderFactory(
            Microsoft.Extensions.Options.Options.Create(options))
            .Create();
    }

    [Fact]
    public void Rotation_PreservesPreviouslyEncryptedTokens()
    {
        var previous = CreateCertificate("previous");
        var current = CreateCertificate("current");

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var options = new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = previous,
            CertificatePassword = Password
        };

        var tokens = new WorkspaceInvitationTokenService(
            new AccountVerificationTokenService());

        var invitationId = Guid.NewGuid();
        var token = tokens.GenerateToken();

        string encrypted;

        using (var original = CreateProvider(options))
        {
            encrypted = new WorkspaceInvitationTokenProtector(
                original.Provider, tokens)
                .Protect(invitationId, token);
        }

        options.CertificatePath = current;

        options.HistoricalCertificates =
        [
            new()
            {
                CertificatePath = previous,
                CertificatePassword = Password
            }
        ];

        string newEncrypted;

        using (var rotated = CreateProvider(options))
        {
            var protector =
                new WorkspaceInvitationTokenProtector(
                    rotated.Provider, tokens);

            Assert.True(protector.TryUnprotect(
                invitationId, encrypted, out var recovered));

            Assert.Equal(token, recovered);

            newEncrypted = protector.Protect(
                invitationId, token);
        }

        using var restarted = CreateProvider(options);

        var restartedProtector =
            new WorkspaceInvitationTokenProtector(
                restarted.Provider, tokens);

        Assert.True(restartedProtector.TryUnprotect(
            invitationId, encrypted, out var originalToken));

        Assert.True(restartedProtector.TryUnprotect(
            invitationId, newEncrypted, out var newToken));

        Assert.Equal(token, originalToken);
        Assert.Equal(token, newToken);
    }

    [Fact]
    public void DuplicateCertificates_AreRejected()
    {
        var certificate = CreateCertificate("duplicate");

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var options = new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = certificate,
            CertificatePassword = Password,
            HistoricalCertificates =
            [
                new()
                {
                    CertificatePath = certificate,
                    CertificatePassword = Password
                }
            ]
        };

        Assert.Throws<InvalidOperationException>(() =>
        {
            using var provider = CreateProvider(options);
        });

        Assert.Empty(keys.GetFiles("key-*.xml"));
    }

    [Fact]
    public void MissingHistoricalCertificate_IsRejected()
    {
        var certificate = CreateCertificate("current");

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var options = new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = certificate,
            CertificatePassword = Password,
            HistoricalCertificates =
            [
                new()
                {
                    CertificatePath =
                        Path.Combine(root, "missing.pfx"),
                    CertificatePassword = Password
                }
            ]
        };

        Assert.Throws<InvalidOperationException>(() =>
        {
            using var provider = CreateProvider(options);
        });

        Assert.Empty(keys.GetFiles("key-*.xml"));
    }


    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
