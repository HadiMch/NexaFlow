using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationIdentityKey
{
    public static bool TryCreate(
        string? provider,
        string? issuer,
        string? subject,
        out string key)
    {
        key = string.Empty;

        if (!ExternalAuthenticationProviders.IsSupported(provider) ||
            !IsValidIdentifier(
                issuer,
                ExternalAuthenticationSecurity.MaximumIssuerLength) ||
            !IsValidIdentifier(
                subject,
                ExternalAuthenticationSecurity.MaximumProviderSubjectLength))
        {
            return false;
        }

        var canonical = JsonSerializer.Serialize(
            new[] { provider, issuer, subject });

        key = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(canonical)));

        return true;
    }

    private static bool IsValidIdentifier(
        string? value,
        int maximumLength)
    {
        return !string.IsNullOrWhiteSpace(value) &&
               value.Length <= maximumLength &&
               string.Equals(value, value.Trim(), StringComparison.Ordinal) &&
               !value.Any(char.IsControl);
    }
}
