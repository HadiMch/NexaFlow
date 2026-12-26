using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using System.Xml;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationKeyProviderFactory(
    IOptions<WorkspaceInvitationKeyOptions> options)
{
    public const string ApplicationName =
        "NexaFlow.WorkspaceInvitations.v1";

    public WorkspaceInvitationKeyProvider Create()
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.KeyDirectory) ||
            string.IsNullOrWhiteSpace(settings.CertificatePath) ||
            string.IsNullOrEmpty(settings.CertificatePassword))
        {
            throw new InvalidOperationException(
                "Persistent invitation key configuration is required.");
        }

        var certificates = new List<X509Certificate2>();
        ServiceProvider? owner = null;

        try
        {
            var validation =
                new WorkspaceInvitationKeyOptionsValidator()
                    .Validate(null, settings);

            if (validation.Failed)
            {
                throw new InvalidOperationException(
                    "Invalid invitation encryption configuration.");
            }

            var directory = new DirectoryInfo(
                settings.KeyDirectory);

            if (!directory.Exists)
            {
                throw new InvalidOperationException(
                    "The invitation key directory must be provisioned.");
            }

            certificates.Add(
                WorkspaceInvitationCertificateLoader.Load(
                    settings.CertificatePath,
                    settings.CertificatePassword,
                    active: true));

            foreach (var historical in settings.HistoricalCertificates)
            {
                certificates.Add(
                    WorkspaceInvitationCertificateLoader.Load(
                        historical.CertificatePath,
                        historical.CertificatePassword!,
                        active: false));
            }

            if (certificates.Select(item => item.Thumbprint)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != certificates.Count)
            {
                throw new InvalidOperationException(
                    "Duplicate invitation certificates.");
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

            WorkspaceInvitationKeyRepositoryValidator.Validate(
                directory, manager);

            var provider =
                owner.GetRequiredService<IDataProtectionProvider>();

            var probe = provider.CreateProtector(
                "NexaFlow.WorkspaceInvitations.StartupProbe.v1");

            var challenge = Guid.NewGuid().ToString("N");

            if (probe.Unprotect(probe.Protect(challenge)) != challenge)
            {
                throw new InvalidOperationException(
                    "Invitation encryption self-check failed.");
            }

            return new WorkspaceInvitationKeyProvider(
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
                "Unable to initialize persistent invitation encryption.");
        }
    }
}
