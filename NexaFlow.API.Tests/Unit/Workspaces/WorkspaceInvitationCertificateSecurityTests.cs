using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationCertificateSecurityTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("weak-rsa")]
    public void InvalidCertificate_FailsClosed(string scenario)
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            $"nexaflow-certificate-test-{Guid.NewGuid():N}");

        Directory.CreateDirectory(root);

        try
        {
            var keys = Directory.CreateDirectory(
                Path.Combine(root, "keys"));

            var certificatePath =
                Path.Combine(root, "certificate.pfx");

            const string password =
                "SyntheticCertificateTestPassword!";

            using var rsa = RSA.Create(
                scenario == "weak-rsa" ? 1024 : 2048);

            var request = new CertificateRequest(
                "CN=NexaFlow Certificate Security Test",
                rsa,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            var now = DateTimeOffset.UtcNow;

            var start = scenario == "future"
                ? now.AddDays(1)
                : now.AddDays(-10);

            var end = scenario == "expired"
                ? now.AddDays(-1)
                : now.AddDays(30);

            using var certificate =
                request.CreateSelfSigned(start, end);

            File.WriteAllBytes(
                certificatePath,
                certificate.Export(
                    X509ContentType.Pfx,
                    password));

            var settings = new WorkspaceInvitationKeyOptions
            {
                KeyDirectory = keys.FullName,
                CertificatePath = certificatePath,
                CertificatePassword = password
            };

            var factory =
                new WorkspaceInvitationKeyProviderFactory(
                    Microsoft.Extensions.Options.Options.Create(
                        settings));

            var error =
                Assert.Throws<InvalidOperationException>(() =>
                {
                    using var provider = factory.Create();
                });

            Assert.DoesNotContain(password, error.ToString());
            Assert.Empty(keys.GetFiles("key-*.xml"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
