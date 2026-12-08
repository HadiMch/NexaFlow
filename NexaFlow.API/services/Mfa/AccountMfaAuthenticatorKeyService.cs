using System.Security.Cryptography;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaAuthenticatorKeyService
{
    public string GenerateKey()
    {
        var bytes = RandomNumberGenerator.GetBytes(
            AccountMfaSecurity.AuthenticatorKeyBytes);

        try
        {
            return AccountMfaBase32.Encode(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public string BuildEnrollmentUri(
        string email,
        string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (key.Length != 32 ||
            key.Any(character =>
                !(character is >= 'A' and <= 'Z' ||
                  character is >= '2' and <= '7')))
        {
            throw new ArgumentException(
                "Invalid authenticator key.",
                nameof(key));
        }

        var issuer = Uri.EscapeDataString(
            AccountMfaSecurity.Issuer);

        var account = Uri.EscapeDataString(email.Trim());

        return $"otpauth://totp/{issuer}:{account}" +
            $"?secret={key}&issuer={issuer}" +
            $"&algorithm=SHA1" +
            $"&digits={AccountMfaSecurity.AuthenticatorCodeLength}" +
            $"&period={AccountMfaSecurity.AuthenticatorPeriodSeconds}";
    }
}
