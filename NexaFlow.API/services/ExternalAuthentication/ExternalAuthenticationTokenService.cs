using System.Security.Cryptography;
using Microsoft.AspNetCore.WebUtilities;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationTokenService
{
    public string Generate()
    {
        return WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(
                ExternalAuthenticationSecurity.TokenBytes));
    }

    public bool TryHash(string? token, out string hash)
    {
        hash = string.Empty;

        if (token is null || token.Length != 43)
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
        catch (ArgumentException)
        {
            return false;
        }

        if (bytes.Length != ExternalAuthenticationSecurity.TokenBytes)
            return false;

        if (!string.Equals(
            token,
            WebEncoders.Base64UrlEncode(bytes),
            StringComparison.Ordinal))
        {
            return false;
        }

        hash = Convert.ToHexString(SHA256.HashData(bytes));

        return true;
    }
}
