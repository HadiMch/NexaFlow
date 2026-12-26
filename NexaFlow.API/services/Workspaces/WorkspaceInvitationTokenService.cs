using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationTokenService(
    AccountVerificationTokenService verificationTokens)
{
    public const int TokenByteLength = 32;
    public const int EncodedTokenLength = 43;

    public string GenerateToken()
    {
        return WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(TokenByteLength));
    }

    public bool IsValidToken(string? token)
    {
        if (token is null ||
            token.Length != EncodedTokenLength)
        {
            return false;
        }

        if (token.Any(character =>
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
                "Invalid workspace invitation token.",
                nameof(token));
        }

        return verificationTokens.HashToken(token);
    }

    public bool MatchesToken(
        string? token,
        string? expectedHash)
    {
        return IsValidToken(token) &&
            verificationTokens.MatchesHash(
                token,
                expectedHash);
    }
}
