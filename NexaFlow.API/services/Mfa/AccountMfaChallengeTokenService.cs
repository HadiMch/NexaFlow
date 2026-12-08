using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaChallengeTokenService
{
    public string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(
            AccountMfaSecurity.ChallengeTokenBytes);

        try
        {
            return WebEncoders.Base64UrlEncode(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public static bool TryHash(
        string? token,
        out string hash)
    {
        hash = string.Empty;

        if (string.IsNullOrEmpty(token) ||
            token.Length != 43)
            return false;

        if (token.Any(character =>
            !(character is >= 'A' and <= 'Z' ||
              character is >= 'a' and <= 'z' ||
              character is >= '0' and <= '9' ||
              character is '-' or '_')))
            return false;

        byte[] bytes;

        try
        {
            bytes = WebEncoders.Base64UrlDecode(token);
        }
        catch (FormatException)
        {
            return false;
        }

        try
        {
            if (bytes.Length !=
                AccountMfaSecurity.ChallengeTokenBytes)
                return false;

            if (!string.Equals(
                WebEncoders.Base64UrlEncode(bytes),
                token,
                StringComparison.Ordinal))
                return false;

            hash = Convert.ToHexString(
                SHA256.HashData(bytes));

            return true;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }
}
