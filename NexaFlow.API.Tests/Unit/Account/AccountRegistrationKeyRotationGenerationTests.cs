using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Account;


namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationKeyRotationGenerationTests
{
    [Fact]
    public void NewKeys_UseReplacementCertificate()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(
                Path.GetTempPath(),
                $"nexaflow-registration-key-generation-{Guid.NewGuid():N}"));

        try
        {
            using var previous = CreateCertificate("Previous");
            using var current = CreateCertificate("Current");

            var tokens = new AccountRegistrationTokenService(
                new AccountVerificationTokenService());

            var registrationId = Guid.NewGuid();
            var token = tokens.GenerateToken();

            string originalPayload;

            using (var original = CreateServices(
                directory, previous, previous))
            {
                var manager =
                    original.GetRequiredService<IKeyManager>();

                manager.CreateNewKey(
                    DateTimeOffset.UtcNow.AddMinutes(-1),
                    DateTimeOffset.UtcNow.AddDays(90));

                var protector = new AccountRegistrationTokenProtector(
                    original.GetRequiredService<IDataProtectionProvider>(),
                    tokens);

                originalPayload = protector.Protect(
                    registrationId, token);
            }

            Guid newKeyId;

            using (var rotated = CreateServices(
                directory, current, previous, current))
            {
                var manager =
                    rotated.GetRequiredService<IKeyManager>();

                var now = DateTimeOffset.UtcNow;

                newKeyId = manager.CreateNewKey(
                    now.AddSeconds(-1),
                    now.AddDays(90)).KeyId;
            }

            var newFile = Path.Combine(
                directory.FullName,
                $"key-{newKeyId:D}.xml");

            Assert.True(File.Exists(newFile));

            var isolated = directory.CreateSubdirectory("isolated");
            File.Copy(
                newFile,
                Path.Combine(isolated.FullName, Path.GetFileName(newFile)));

            string newPayload;

            using (var currentOnly = CreateServices(
                isolated, current, current))
            {
                var protector = new AccountRegistrationTokenProtector(
                    currentOnly.GetRequiredService<IDataProtectionProvider>(),
                    tokens);

                newPayload = protector.Protect(registrationId, token);

                Assert.True(protector.TryUnprotect(
                    registrationId, newPayload, out var recovered));

                Assert.Equal(token, recovered);
            }

            using var restarted = CreateServices(
                directory, current, previous, current);

            var restartedProtector =
                new AccountRegistrationTokenProtector(
                    restarted.GetRequiredService<IDataProtectionProvider>(),
                    tokens);

            Assert.True(restartedProtector.TryUnprotect(
                registrationId, originalPayload, out var oldToken));

            Assert.True(restartedProtector.TryUnprotect(
                registrationId, newPayload, out var newToken));

            Assert.Equal(token, oldToken);
            Assert.Equal(token, newToken);
        }
        finally
        {
            Directory.Delete(directory.FullName, recursive: true);
        }
    }

    private static ServiceProvider CreateServices(
        DirectoryInfo directory,
        X509Certificate2 active,
        params X509Certificate2[] certificates)
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddDataProtection()
            .SetApplicationName(
                AccountRegistrationKeyProviderFactory.ApplicationName)
            .PersistKeysToFileSystem(directory)
            .ProtectKeysWithCertificate(active)
            .UnprotectKeysWithAnyCertificate(certificates)
            .DisableAutomaticKeyGeneration();

        return services.BuildServiceProvider();
    }

    private static X509Certificate2 CreateCertificate(string name)
    {
        using var rsa = RSA.Create(2048);

        var request = new CertificateRequest(
            $"CN=NexaFlow {name}",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        return request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(30));
    }
}
