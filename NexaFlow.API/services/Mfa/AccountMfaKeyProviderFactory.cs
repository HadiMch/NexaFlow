using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using System.Xml;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaKeyProviderFactory(
    IOptions<AccountMfaKeyOptions> options)
{
    public const string ApplicationName =
        "NexaFlow.AccountMfa.v1";

    public AccountMfaKeyProvider Create()
    {
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.KeyDirectory) ||
            string.IsNullOrWhiteSpace(settings.CertificatePath) ||
            string.IsNullOrEmpty(settings.CertificatePassword))
        {
            throw new InvalidOperationException(
                "Persistent MFA key configuration is required.");
        }

        var certificates = new List<X509Certificate2>();
        ServiceProvider? owner = null;

        try
        {
            var validation =
                new AccountMfaKeyOptionsValidator()
                    .Validate(null, settings);

            if (validation.Failed)
            {
                throw new InvalidOperationException(
                    "Invalid MFA encryption configuration.");
            }

            var directory = new DirectoryInfo(
                settings.KeyDirectory);

            if (!directory.Exists)
            {
                throw new InvalidOperationException(
                    "The MFA key directory must be provisioned.");
            }

            certificates.Add(
                AccountRegistrationCertificateLoader.Load(
                    settings.CertificatePath,
                    settings.CertificatePassword,
                    active: true));

            foreach (var historical in settings.HistoricalCertificates)
            {
                certificates.Add(
                    AccountRegistrationCertificateLoader.Load(
                        historical.CertificatePath,
                        historical.CertificatePassword!,
                        active: false));
            }

            if (certificates.Select(item => item.Thumbprint)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != certificates.Count)
            {
                throw new InvalidOperationException(
                    "Duplicate MFA certificates.");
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

            AccountRegistrationKeyRepositoryValidator.Validate(
                directory, manager);

            var provider =
                owner.GetRequiredService<IDataProtectionProvider>();

            var probe = provider.CreateProtector(
                "NexaFlow.AccountMfa.StartupProbe.v1");

            var challenge = Guid.NewGuid().ToString("N");

            if (probe.Unprotect(probe.Protect(challenge)) != challenge)
            {
                throw new InvalidOperationException(
                    "MFA encryption self-check failed.");
            }

            return new AccountMfaKeyProvider(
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
                "Unable to initialize persistent MFA encryption.");
        }
    }
}
