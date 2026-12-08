using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaKeyProtector(
    IDataProtectionProvider provider)
{
    private const string Purpose =
        "NexaFlow.AccountMfa.AuthenticatorKey.v1";

    public const int MaximumProtectedLength = 2048;

    public string Protect(string userId, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (!IsValidKey(key))
            throw new ArgumentException(
                "Invalid authenticator key.",
                nameof(key));

        var result = provider
            .CreateProtector(Purpose, userId)
            .Protect(key);

        if (result.Length > MaximumProtectedLength)
            throw new InvalidOperationException(
                "Protected MFA key exceeds its limit.");

        return result;
    }

    public bool TryUnprotect(
        string userId,
        string? protectedKey,
        out string key)
    {
        key = string.Empty;

        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(protectedKey) ||
            protectedKey.Length > MaximumProtectedLength)
        {
            return false;
        }

        try
        {
            var candidate = provider
                .CreateProtector(Purpose, userId)
                .Unprotect(protectedKey);

            if (!IsValidKey(candidate))
                return false;

            key = candidate;
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsValidKey(string? key)
    {
        return key is { Length: 32 } &&
            key.All(character =>
                character is >= 'A' and <= 'Z' ||
                character is >= '2' and <= '7');
    }
}
