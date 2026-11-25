using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace NexaFlow.API.Services.Account;

public sealed class AccountVerificationTokenService
{
    public const int MaxEncodedTokenLength = 4096;
    private const int HashLength = 64;

    public string HashToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException(
                "A valid verification token is required.",
                nameof(token));
        }

        var bytes = Encoding.UTF8.GetBytes(token);

        return Convert.ToHexString(
            SHA256.HashData(bytes));
    }

    public bool MatchesHash(
        string? token,
        string? expectedHash)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            string.IsNullOrWhiteSpace(expectedHash) ||
            expectedHash.Length != HashLength)
        {
            return false;
        }

        try
        {
            var actualHash = SHA256.HashData(
                Encoding.UTF8.GetBytes(token));

            var storedHash =
                Convert.FromHexString(expectedHash);

            return CryptographicOperations.FixedTimeEquals(
                actualHash,
                storedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool TryDecodeToken(
        string? encodedToken,
        out string token)
    {
        token = string.Empty;

        if (string.IsNullOrWhiteSpace(encodedToken) ||
            encodedToken.Length > MaxEncodedTokenLength)
        {
            return false;
        }

        if (encodedToken.Any(character =>
            !char.IsAsciiLetterOrDigit(character) &&
            character != '-' &&
            character != '_'))
        {
            return false;
        }

        try
        {
            var bytes =
                WebEncoders.Base64UrlDecode(encodedToken);

            var utf8 = new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false,
                throwOnInvalidBytes: true);

            var decodedToken = utf8.GetString(bytes);

            if (string.IsNullOrWhiteSpace(decodedToken) ||
                decodedToken.Any(char.IsControl))
            {
                return false;
            }

            if (!string.Equals(
                WebEncoders.Base64UrlEncode(bytes),
                encodedToken,
                StringComparison.Ordinal))
            {
                return false;
            }

            token = decodedToken;

            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}