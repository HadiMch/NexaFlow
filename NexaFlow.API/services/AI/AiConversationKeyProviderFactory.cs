using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using System.Xml;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationKeyProviderFactory(
    IOptions<AiConversationKeyOptions> options)
{
    public const string ApplicationName =
        "NexaFlow.AiConversations.v1";

    public AiConversationKeyProvider Create()
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.KeyDirectory) ||
            string.IsNullOrWhiteSpace(settings.CertificatePath) ||
            string.IsNullOrEmpty(settings.CertificatePassword))
        {
            throw new InvalidOperationException(
                "Persistent AI conversation key configuration is required.");
        }

        var certificates = new List<X509Certificate2>();
        ServiceProvider? owner = null;

        try
        {
            var validation =
                new AiConversationKeyOptionsValidator()
                    .Validate(null, settings);

            if (validation.Failed)
            {
                throw new InvalidOperationException(
                    "Invalid AI conversation encryption configuration.");
            }

            var directory = new DirectoryInfo(
                settings.KeyDirectory);

            if (!directory.Exists)
            {
                throw new InvalidOperationException(
                    "The AI conversation key directory must be provisioned.");
            }

            certificates.Add(
                AiConversationCertificateLoader.Load(
                    settings.CertificatePath,
                    settings.CertificatePassword,
                    active: true));

            foreach (var historical in settings.HistoricalCertificates)
            {
                certificates.Add(
                    AiConversationCertificateLoader.Load(
                        historical.CertificatePath,
                        historical.CertificatePassword!,
                        active: false));
            }

            if (certificates.Select(item => item.Thumbprint)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != certificates.Count)
            {
                throw new InvalidOperationException(
                    "Duplicate AI conversation certificates.");
            }

            var available = certificates.ToArray();

            var services = new ServiceCollection();

            services.AddLogging();

            services.AddDataProtection()
                .SetApplicationName(ApplicationName)
                .PersistKeysToFileSystem(directory)
                .ProtectKeysWithCertificate(available[0])
                .UnprotectKeysWithAnyCertificate(available);

            owner = services.BuildServiceProvider();

            var manager =
                owner.GetRequiredService<IKeyManager>();

            AiConversationKeyRepositoryValidator.Validate(
                directory, manager);

            var provider =
                owner.GetRequiredService<IDataProtectionProvider>();

            var probe = provider.CreateProtector(
                "NexaFlow.AiConversations.StartupProbe.v1");

            var challenge = Guid.NewGuid().ToString("N");

            if (probe.Unprotect(probe.Protect(challenge)) != challenge)
            {
                throw new InvalidOperationException(
                    "AI conversation encryption self-check failed.");
            }

            return new AiConversationKeyProvider(
                provider, owner, available);
        }
        catch (Exception error) when (
            error is CryptographicException or
            IOException or
            UnauthorizedAccessException or
            InvalidOperationException or XmlException)
        {
            owner?.Dispose();

            foreach (var certificate in certificates)
            {
                certificate.Dispose();
            }

            throw new InvalidOperationException(
                "Unable to initialize persistent AI conversation encryption.");
        }
    }
}
