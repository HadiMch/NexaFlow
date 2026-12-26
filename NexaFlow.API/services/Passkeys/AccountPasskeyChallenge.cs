using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace NexaFlow.API.Services.Passkeys;

internal static class AccountPasskeyChallenge
{
    internal static string HashFromOptions(string optionsJson)
    {
        try
        {
            using var document = JsonDocument.Parse(optionsJson);

            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty(
                    "challenge",
                    out var challengeElement) ||
                challengeElement.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException(
                    "WebAuthn challenge is missing or invalid.");
            }

            var challenge = challengeElement.GetString();

            if (string.IsNullOrWhiteSpace(challenge))
                throw new InvalidOperationException(
                    "WebAuthn challenge is missing or invalid.");

            var bytes = WebEncoders.Base64UrlDecode(challenge);

            if (bytes.Length == 0)
                throw new InvalidOperationException(
                    "WebAuthn challenge cannot be empty.");

            return Convert.ToHexString(
                SHA256.HashData(bytes));
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "WebAuthn options JSON is invalid.",
                exception);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "WebAuthn challenge encoding is invalid.",
                exception);
        }
    }

    internal static byte[] CreateUserHandle(string userId) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(userId));
}
