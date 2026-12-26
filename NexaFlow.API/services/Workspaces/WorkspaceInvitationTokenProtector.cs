using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationTokenProtector(
    IDataProtectionProvider provider,
    WorkspaceInvitationTokenService tokens)
{
    private const string Purpose =
        "NexaFlow.WorkspaceInvitations.DeliveryToken.v1";

    public const int MaximumProtectedLength = 2048;

    public string Protect(Guid invitationId, string token)
    {
        if (invitationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid invitation identifier.",
                nameof(invitationId));
        }

        if (!tokens.IsValidToken(token))
        {
            throw new ArgumentException(
                "Invalid invitation token.",
                nameof(token));
        }

        var protectedToken = CreateProtector(invitationId)
            .Protect(token);

        if (protectedToken.Length > MaximumProtectedLength)
        {
            throw new InvalidOperationException(
                "Protected invitation token exceeds its limit.");
        }

        return protectedToken;
    }

    public bool TryUnprotect(
        Guid invitationId,
        string? protectedToken,
        out string token)
    {
        token = string.Empty;

        if (invitationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(protectedToken) ||
            protectedToken.Length > MaximumProtectedLength)
        {
            return false;
        }

        try
        {
            var candidate = CreateProtector(invitationId)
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

    private IDataProtector CreateProtector(Guid invitationId)
    {
        return provider.CreateProtector(
            Purpose,
            invitationId.ToString("N"));
    }
}
