using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationRecipientService(
    ILookupNormalizer normalizer)
{
    public bool TryNormalize(
        string? input,
        out string email,
        out string normalizedEmail)
    {
        email = string.Empty;
        normalizedEmail = string.Empty;

        if (string.IsNullOrWhiteSpace(input) ||
            input.Any(char.IsControl))
        {
            return false;
        }

        var candidate = input.Trim();

        if (candidate.Length > 254 ||
            !EmailAddressValidator.IsValid(candidate))
        {
            return false;
        }

        var normalized = normalizer.NormalizeEmail(candidate);

        if (string.IsNullOrWhiteSpace(normalized) ||
            normalized.Length > 256 ||
            normalized.Any(char.IsControl))
        {
            return false;
        }

        email = candidate;
        normalizedEmail = normalized;

        return true;
    }
}
