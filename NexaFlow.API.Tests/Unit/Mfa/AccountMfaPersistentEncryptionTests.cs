using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Tests.Unit.Mfa;

public sealed class AccountMfaPersistentEncryptionTests
    : IDisposable
{
    private const string Password =
        "SyntheticMfaCertificateTestPassword!";

    private readonly string root = Path.Combine(
        Path.GetTempPath(),
        $"nexaflow-mfa-encryption-{Guid.NewGuid():N}");

    private string CreateCertificate(string name)
    {
        Directory.CreateDirectory(root);

        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            $"CN=NexaFlow MFA {name}",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(30));

        var path = Path.Combine(root, $"{name}.pfx");

        File.WriteAllBytes(
            path,
            certificate.Export(
                X509ContentType.Pfx,
                Password));

        return path;
    }

    private static AccountMfaKeyProvider CreateProvider(
        AccountMfaKeyOptions options)
    {
        return new AccountMfaKeyProviderFactory(
            Microsoft.Extensions.Options.Options.Create(options))
            .Create();
    }

    [Fact]
    public void Restart_PreservesAuthenticatorEncryption()
    {
        var certificate = CreateCertificate("restart");

        var directory = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var options = new AccountMfaKeyOptions
        {
            KeyDirectory = directory.FullName,
            CertificatePath = certificate,
            CertificatePassword = Password
        };

        var key =
            new AccountMfaAuthenticatorKeyService().GenerateKey();

        string encrypted;

        using (var provider = CreateProvider(options))
        {
            encrypted = new AccountMfaKeyProtector(
                provider.Provider)
                .Protect("synthetic-account", key);
        }

        using var restarted = CreateProvider(options);

        var protector =
            new AccountMfaKeyProtector(restarted.Provider);

        Assert.True(protector.TryUnprotect(
            "synthetic-account",
            encrypted,
            out var recovered));

        Assert.Equal(key, recovered);

        Assert.False(protector.TryUnprotect(
            "different-account",
            encrypted,
            out _));

        Assert.NotEmpty(directory.GetFiles("key-*.xml"));
    }

    [Fact]
    public void CertificateRotation_PreservesExistingAuthenticatorKeys()
    {
        var previous = CreateCertificate("previous");
        var current = CreateCertificate("current");

        var directory = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var options = new AccountMfaKeyOptions
        {
            KeyDirectory = directory.FullName,
            CertificatePath = previous,
            CertificatePassword = Password
        };

        var key =
            new AccountMfaAuthenticatorKeyService().GenerateKey();

        string encrypted;

        using (var provider = CreateProvider(options))
        {
            encrypted = new AccountMfaKeyProtector(
                provider.Provider)
                .Protect("synthetic-account", key);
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

        using var rotated = CreateProvider(options);

        var protector =
            new AccountMfaKeyProtector(rotated.Provider);

        Assert.True(protector.TryUnprotect(
            "synthetic-account",
            encrypted,
            out var recovered));

        Assert.Equal(key, recovered);
    }

    [Fact]
    public void MissingHistoricalCertificate_PreventsStartup()
    {
        var previous = CreateCertificate("required");
        var current = CreateCertificate("replacement");

        var directory = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var options = new AccountMfaKeyOptions
        {
            KeyDirectory = directory.FullName,
            CertificatePath = previous,
            CertificatePassword = Password
        };

        using (var provider = CreateProvider(options))
        {
            _ = new AccountMfaKeyProtector(provider.Provider)
                .Protect(
                    "synthetic-account",
                    new AccountMfaAuthenticatorKeyService()
                        .GenerateKey());
        }

        options.CertificatePath = current;

        Assert.Throws<InvalidOperationException>(() =>
        {
            using var provider = CreateProvider(options);
        });
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
