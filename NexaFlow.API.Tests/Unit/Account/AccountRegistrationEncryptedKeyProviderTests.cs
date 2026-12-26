using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;


namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationEncryptedKeyProviderTests
    : IDisposable
{
    private const string Password =
        "SyntheticRegistrationCertificatePassword!";

    private readonly string root = Path.Combine(
        Path.GetTempPath(),
        $"nexaflow-registration-encrypted-keys-{Guid.NewGuid():N}");

    private AccountRegistrationKeyOptions CreateOptions()
    {
        Directory.CreateDirectory(root);

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var certificatePath =
            Path.Combine(root, "certificate.pfx");

        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            "CN=NexaFlow Registration Test",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        using var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(30));

        File.WriteAllBytes(
            certificatePath,
            certificate.Export(
                X509ContentType.Pfx,
                Password));

        return new AccountRegistrationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = certificatePath,
            CertificatePassword = Password
        };
    }

    private static AccountRegistrationKeyProviderFactory CreateFactory(
        AccountRegistrationKeyOptions settings)
    {
        return new AccountRegistrationKeyProviderFactory(
            Microsoft.Extensions.Options.Options.Create(settings));
    }

    [Fact]
    public void IndependentProviders_RecoverRegistrationTokens()
    {
        var settings = CreateOptions();

        var tokens = new AccountRegistrationTokenService(
            new AccountVerificationTokenService());

        var registrationId = Guid.NewGuid();
        var token = tokens.GenerateToken();

        string encrypted;

        using (var first = CreateFactory(settings).Create())
        {
            var protector = new AccountRegistrationTokenProtector(
                first.Provider, tokens);

            encrypted = protector.Protect(registrationId, token);
        }

        using var second = CreateFactory(settings).Create();

        var recoveredProtector =
            new AccountRegistrationTokenProtector(
                second.Provider, tokens);

        Assert.True(recoveredProtector.TryUnprotect(
            registrationId,
            encrypted,
            out var recovered));

        Assert.Equal(token, recovered);

        Assert.False(recoveredProtector.TryUnprotect(
            Guid.NewGuid(),
            encrypted,
            out _));
    }

    [Fact]
    public void PersistedKeys_AreEncryptedAtRest()
    {
        var settings = CreateOptions();

        using var provider = CreateFactory(settings).Create();

        var files = Directory.GetFiles(
            settings.KeyDirectory,
            "key-*.xml");

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var content = File.ReadAllText(file);

            Assert.Contains("encryptedSecret", content);
            Assert.Contains("EncryptedData", content);
            Assert.DoesNotContain("<masterKey", content);
            Assert.DoesNotContain(Password, content);
        }
    }

    [Fact]
    public void IncorrectPassword_FailsWithoutExposingSecrets()
    {
        var settings = CreateOptions();

        settings.CertificatePassword = "IncorrectSecretPassword";

        var error = Assert.Throws<InvalidOperationException>(
            () => CreateFactory(settings).Create());

        Assert.DoesNotContain(
            settings.CertificatePassword,
            error.ToString());

        Assert.DoesNotContain(
            settings.CertificatePath,
            error.ToString());
    }

    [Fact]
    public void MissingCertificate_FailsClosed()
    {
        var settings = CreateOptions();

        File.Delete(settings.CertificatePath);

        Assert.Throws<InvalidOperationException>(
            () => CreateFactory(settings).Create());
    }

    [Fact]
    public void MissingKeyDirectory_FailsClosed()
    {
        var settings = CreateOptions();

        Directory.Delete(settings.KeyDirectory);

        Assert.Throws<InvalidOperationException>(
            () => CreateFactory(settings).Create());
    }

    [Fact]
    public void MissingConfiguration_FailsClosed()
    {
        Assert.Throws<InvalidOperationException>(
            () => CreateFactory(
                new AccountRegistrationKeyOptions()).Create());
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
