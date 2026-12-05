using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationTokenService(
    AccountVerificationTokenService verificationTokens)
{
    public const int TokenByteLength = 32;
    public const int TokenLength = 43;

    public string GenerateToken()
    {
        return WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(TokenByteLength));
    }

    public bool IsValidToken(string? token)
    {
        if (token is null ||
            token.Length != TokenLength ||
            token.Any(character =>
                !char.IsAsciiLetterOrDigit(character) &&
                character != '-' &&
                character != '_'))
        {
            return false;
        }

        try
        {
            var bytes = WebEncoders.Base64UrlDecode(token);

            return bytes.Length == TokenByteLength &&
                string.Equals(
                    WebEncoders.Base64UrlEncode(bytes),
                    token,
                    StringComparison.Ordinal);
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

    public string HashToken(string token)
    {
        if (!IsValidToken(token))
        {
            throw new ArgumentException(
                "Invalid registration token.",
                nameof(token));
        }

        return verificationTokens.HashToken(token);
    }

    public bool MatchesToken(
        string? token,
        string? expectedHash)
    {
        return IsValidToken(token) &&
            verificationTokens.MatchesHash(token, expectedHash);
    }
}
