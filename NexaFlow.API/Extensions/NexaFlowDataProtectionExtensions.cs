using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Options;
using NexaFlow.API.Services.DataProtection;

namespace NexaFlow.API.Extensions;

public static class NexaFlowDataProtectionExtensions
{
    private const string ApplicationName = "NexaFlow.Production.v1";

    public static IServiceCollection AddNexaFlowDataProtection(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        if (!environment.IsProduction())
        {
            services.AddDataProtection()
                .SetApplicationName("NexaFlow");

            return services;
        }

        var options = configuration
            .GetSection(DataProtectionKeyOptions.SectionName)
            .Get<DataProtectionKeyOptions>()
            ?? throw new InvalidOperationException(
                "Production Data Protection configuration is incomplete.");

        var validation =
            new DataProtectionKeyOptionsValidator()
                .Validate(null, options);

        if (validation.Failed)
            throw new InvalidOperationException(
                "Invalid production Data Protection configuration: " +
                string.Join("; ", validation.Failures));

        var directory = new DirectoryInfo(options.KeyDirectory);

        if (!directory.Exists)
            throw new InvalidOperationException(
                "The production Data Protection key directory must be provisioned.");

        var certificates =
            new List<System.Security.Cryptography.X509Certificates.X509Certificate2>();

        try
        {
            certificates.Add(DataProtectionCertificateSet.Load(
                options.CertificatePath,
                options.CertificatePassword!,
                active: true));

            foreach (var historical in options.HistoricalCertificates)
            {
                certificates.Add(DataProtectionCertificateSet.Load(
                    historical.CertificatePath,
                    historical.CertificatePassword!,
                    active: false));
            }

            if (certificates
                .Select(c => c.Thumbprint)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != certificates.Count)
            {
                throw new InvalidOperationException(
                    "Duplicate Data Protection certificates.");
            }

            var certificateSet =
                new DataProtectionCertificateSet(certificates);

            services.AddSingleton(certificateSet);

            services.AddDataProtection()
                .SetApplicationName(ApplicationName)
                .PersistKeysToFileSystem(directory)
                .ProtectKeysWithCertificate(certificateSet.Active)
                .UnprotectKeysWithAnyCertificate(
                    certificateSet.All.ToArray());

            services.AddHostedService<DataProtectionStartupValidator>();

            return services;
        }
        catch
        {
            foreach (var certificate in certificates)
                certificate.Dispose();

            throw;
        }
    }
}