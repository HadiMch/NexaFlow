using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;

namespace NexaFlow.API.Services.DataProtection;

public sealed class DataProtectionStartupValidator(
    IDataProtectionProvider provider,
    IKeyManager manager,

    IConfiguration configuration) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var path = configuration["DataProtection:KeyDirectory"];

            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException(
                    "Data Protection key directory is missing.");

            var directory = new DirectoryInfo(path);

            if (!directory.Exists)
                throw new InvalidOperationException(
                    "Data Protection key directory is missing.");

            var protector = provider.CreateProtector(
                "NexaFlow.AspNetCore.StartupProbe.v1");

            var challenge = Guid.NewGuid().ToString("N");

            if (protector.Unprotect(protector.Protect(challenge)) != challenge)
                throw new CryptographicException(
                    "Data Protection startup self-test failed.");

            ValidateRepository(directory);

            return Task.CompletedTask;
        }
        catch (Exception error) when (
            error is CryptographicException or
            IOException or
            UnauthorizedAccessException or
            InvalidOperationException or
            XmlException)
        {
            throw new InvalidOperationException(
                "Production Data Protection initialization failed.", error);
        }
    }

    private void ValidateRepository(DirectoryInfo directory)
    {
        var expected = new HashSet<Guid>();

        foreach (var file in directory.EnumerateFiles("*.xml"))
        {
            using var reader = XmlReader.Create(
                file.FullName,
                new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = 1048576
                });

            var root = XDocument.Load(reader).Root;

            if (root?.Name.LocalName == "revocation")
                continue;

            if (root?.Name.LocalName != "key" ||
                !Guid.TryParse(root.Attribute("id")?.Value, out var id) ||
                id == Guid.Empty ||
                !expected.Add(id))
                throw new InvalidOperationException(
                    "Invalid Data Protection key repository.");

            if (!root.Descendants().Any(x =>
                    x.Name.LocalName == "encryptedSecret") ||
                !root.Descendants().Any(x =>
                    x.Name.LocalName == "EncryptedData") ||
                root.Descendants().Any(x =>
                    x.Name.LocalName == "masterKey"))
                throw new InvalidOperationException(
                    "Unencrypted Data Protection key material detected.");
        }

        var keys = manager.GetAllKeys();

        if (!expected.SetEquals(keys.Select(k => k.KeyId)))
            throw new InvalidOperationException(
                "Data Protection repository and key manager disagree.");

        foreach (var key in keys)
        {
            if (key.CreateEncryptor() is null)
                throw new CryptographicException(
                    "A persisted Data Protection key cannot be recovered.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) =>
        Task.CompletedTask;
}