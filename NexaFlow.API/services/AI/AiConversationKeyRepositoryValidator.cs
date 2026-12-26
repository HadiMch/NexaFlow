using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.KeyManagement;

namespace NexaFlow.API.Services.AI;

internal static class AiConversationKeyRepositoryValidator
{
    public static void Validate(
        DirectoryInfo directory,
        IKeyManager manager)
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
            {
                continue;
            }

            if (root?.Name.LocalName != "key" ||
                !Guid.TryParse(
                    root.Attribute("id")?.Value,
                    out var id) ||
                id == Guid.Empty ||
                !expected.Add(id))
            {
                throw new InvalidOperationException(
                    "Invalid AI conversation key repository.");
            }

            if (!root.Descendants().Any(item =>
                    item.Name.LocalName == "encryptedSecret") ||
                !root.Descendants().Any(item =>
                    item.Name.LocalName == "EncryptedData") ||
                root.Descendants().Any(item =>
                    item.Name.LocalName == "masterKey"))
            {
                throw new InvalidOperationException(
                    "AI conversation key encryption is required.");
            }
        }

        var keys = manager.GetAllKeys();

        if (!expected.SetEquals(keys.Select(key => key.KeyId)))
        {
            throw new InvalidOperationException(
                "AI conversation key repository is inconsistent.");
        }

        foreach (var key in keys)
        {
            var encryptor = key.CreateEncryptor();

            if (encryptor is null)
            {
                throw new InvalidOperationException(
                    "AI conversation key could not be recovered.");
            }
        }
    }
}
