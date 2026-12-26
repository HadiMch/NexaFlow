using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationTokenProtector(
    IDataProtectionProvider provider,
    AccountRegistrationTokenService tokens)
{
    private const string Purpose =
        "NexaFlow.AccountRegistration.DeliveryToken.v1";

    public const int MaximumProtectedLength = 2048;

    public string Protect(Guid requestId, string token)
    {
        if (requestId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid registration identifier.",
                nameof(requestId));
        }

        if (!tokens.IsValidToken(token))
        {
            throw new ArgumentException(
                "Invalid registration token.",
                nameof(token));
        }

        var protectedToken = CreateProtector(requestId)
            .Protect(token);

        if (protectedToken.Length > MaximumProtectedLength)
        {
            throw new InvalidOperationException(
                "Protected registration token exceeds its limit.");
        }

        return protectedToken;
    }

    public bool TryUnprotect(
        Guid requestId,
        string? protectedToken,
        out string token)
    {
        token = string.Empty;

        if (requestId == Guid.Empty ||
            string.IsNullOrWhiteSpace(protectedToken) ||
            protectedToken.Length > MaximumProtectedLength)
        {
            return false;
        }

        try
        {
            var candidate = CreateProtector(requestId)
                .Unprotect(protectedToken);

            if (!tokens.IsValidToken(candidate))
            {
                return false;
            }

            token = candidate;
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

    private IDataProtector CreateProtector(Guid requestId)
    {
        return provider.CreateProtector(
            Purpose,
            requestId.ToString("N"));
    }
}
