using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography.X509Certificates;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed partial class WorkspaceInvitationCertificateRotationTests
{
    [Fact]
    public void MissingHistoricalPrivateKey_PreventsStartup()
    {
        var previous = CreateCertificate("previous-required");
        var current = CreateCertificate("current-only");

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var options = new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = previous,
            CertificatePassword = Password
        };

        using (var original = CreateProvider(options))
        {
        }

        var originalFiles = keys.GetFiles("*.xml")
            .ToDictionary(
                item => item.Name,
                item => File.ReadAllText(item.FullName));

        Assert.NotEmpty(originalFiles);

        options.CertificatePath = current;

        Assert.Throws<InvalidOperationException>(() =>
        {
            using var provider = CreateProvider(options);
        });

        var remaining = keys.GetFiles("*.xml");

        Assert.Equal(originalFiles.Count, remaining.Length);

        foreach (var file in remaining)
        {
            Assert.Equal(
                originalFiles[file.Name],
                File.ReadAllText(file.FullName));
        }
    }

    [Fact]
    public void MalformedKeyRepository_PreventsStartup()
    {
        var certificate = CreateCertificate("malformed");

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var file = Path.Combine(
            keys.FullName,
            $"key-{Guid.NewGuid():D}.xml");

        File.WriteAllText(file, "<key>");

        var options = new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = certificate,
            CertificatePassword = Password
        };

        Assert.Throws<InvalidOperationException>(() =>
        {
            using var provider = CreateProvider(options);
        });

        Assert.Single(keys.GetFiles("*.xml"));
        Assert.Equal("<key>", File.ReadAllText(file));
    }


    [Fact]
    public void UnencryptedExistingKeys_PreventStartup()
    {
        var certificate = CreateCertificate("plaintext");

        var keys = Directory.CreateDirectory(
            Path.Combine(root, "keys"));

        var plaintextProvider =
            DataProtectionProvider.Create(keys);

        var protector =
            plaintextProvider.CreateProtector("SyntheticTest");

        _ = protector.Protect("SyntheticPayload");

        var original = keys.GetFiles("key-*.xml");

        Assert.NotEmpty(original);

        var options = new WorkspaceInvitationKeyOptions
        {
            KeyDirectory = keys.FullName,
            CertificatePath = certificate,
            CertificatePassword = Password
        };

        Assert.Throws<InvalidOperationException>(() =>
        {
            using var provider = CreateProvider(options);
        });

        Assert.Equal(
            original.Length,
            keys.GetFiles("key-*.xml").Length);
    }
}
