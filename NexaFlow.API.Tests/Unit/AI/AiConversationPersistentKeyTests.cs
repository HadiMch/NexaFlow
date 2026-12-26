using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationPersistentKeyTests
{
    [Fact]
    public void PersistentKeys_RecoverContentAcrossProviderRestarts()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"nexaflow-ai-keys-{Guid.NewGuid():N}");

        Directory.CreateDirectory(directory);

        try
        {
            var keys = Path.Combine(directory, "keys");
            Directory.CreateDirectory(keys);

            var certificatePath = Path.Combine(
                directory, "certificate.pfx");

            var password = Guid.NewGuid().ToString("N");

            using var rsa = RSA.Create(2048);

            var request = new CertificateRequest(
                "CN=NexaFlow AI Integration Test",
                rsa,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            using var certificate = request.CreateSelfSigned(
                DateTimeOffset.UtcNow.AddDays(-1),
                DateTimeOffset.UtcNow.AddDays(30));

            File.WriteAllBytes(
                certificatePath,
                certificate.Export(
                    X509ContentType.Pfx, password));

            var settings = new AiConversationKeyOptions
            {
                KeyDirectory = keys,
                CertificatePath = certificatePath,
                CertificatePassword = password
            };

            var factory = new AiConversationKeyProviderFactory(
                Microsoft.Extensions.Options.Options.Create(
                    settings));

            var scope = new AiConversationScope(
                "test-account", Guid.NewGuid());

            var conversationId = Guid.NewGuid();
            var messageId = Guid.NewGuid();

            string encryptedContent;
            string encryptedTitle;

            using (var first = factory.Create())
            {
                var content = new AiConversationContentProtector(
                    first.Provider);

                var titles = new AiConversationTitleProtector(
                    first.Provider);

                encryptedContent = content.Protect(
                    scope,
                    conversationId,
                    messageId,
                    "Confidential business analysis");

                encryptedTitle = titles.Protect(
                    scope,
                    conversationId,
                    "Business analysis");
            }

            using (var second = factory.Create())
            {
                var content = new AiConversationContentProtector(
                    second.Provider);

                var titles = new AiConversationTitleProtector(
                    second.Provider);

                Assert.Equal(
                    "Confidential business analysis",
                    content.Unprotect(
                        scope,
                        conversationId,
                        messageId,
                        encryptedContent));

                Assert.Equal(
                    "Business analysis",
                    titles.Unprotect(
                        scope,
                        conversationId,
                        encryptedTitle));
            }

            Assert.NotEmpty(
                Directory.GetFiles(keys, "key-*.xml"));

            foreach (var file in Directory.GetFiles(
                keys, "key-*.xml"))
            {
                var xml = File.ReadAllText(file);

                Assert.Contains("encryptedSecret", xml);
                Assert.Contains("EncryptedData", xml);
                Assert.DoesNotContain("<masterKey", xml);
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
