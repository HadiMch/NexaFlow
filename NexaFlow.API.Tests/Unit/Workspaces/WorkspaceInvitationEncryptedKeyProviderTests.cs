using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationEncryptedKeyProviderTests
    : IDisposable
{
    private const string Password =
        "SyntheticInvitationCertificatePassword!";

    private readonly string root = Path.Combine(
        Path.GetTempPath(),
        $"nexaflow-encrypted-keys-{Guid.NewGuid():N}");

    private WorkspaceInvitationKeyOptions CreateOptions()
    {
        Directory.CreateDirectory(root);

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var certificatePath =
            Path.Combine(root, "certificate.pfx");

        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            "CN=NexaFlow Invitation Test",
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

        return new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = certificatePath,
            CertificatePassword = Password
        };
    }

    private static WorkspaceInvitationKeyProviderFactory CreateFactory(
        WorkspaceInvitationKeyOptions settings)
    {
        return new WorkspaceInvitationKeyProviderFactory(
            Microsoft.Extensions.Options.Options.Create(settings));
    }

    [Fact]
    public void IndependentProviders_RecoverInvitationTokens()
    {
        var settings = CreateOptions();

        var tokens = new WorkspaceInvitationTokenService(
            new AccountVerificationTokenService());

        var invitationId = Guid.NewGuid();
        var token = tokens.GenerateToken();

        string encrypted;

        using (var first = CreateFactory(settings).Create())
        {
            var protector = new WorkspaceInvitationTokenProtector(
                first.Provider, tokens);

            encrypted = protector.Protect(invitationId, token);
        }

        using var second = CreateFactory(settings).Create();

        var recoveredProtector =
            new WorkspaceInvitationTokenProtector(
                second.Provider, tokens);

        Assert.True(recoveredProtector.TryUnprotect(
            invitationId,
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
                new WorkspaceInvitationKeyOptions()).Create());
    }

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
