using Microsoft.Extensions.Options;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationFactory(
    WorkspaceInvitationRecipientService recipients,
    WorkspaceInvitationTokenService tokens,
    IOptions<WorkspaceInvitationOptions> options,
    TimeProvider timeProvider)
{
    public WorkspaceInvitation Create(
        Guid workspaceId,
        string ownerId,
        string recipientEmail,
        out string token)
    {
        token = string.Empty;

        if (workspaceId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid workspace identifier.",
                nameof(workspaceId));
        }

        if (string.IsNullOrWhiteSpace(ownerId) ||
            ownerId.Length > 450 ||
            ownerId.Any(char.IsControl))
        {
            throw new ArgumentException(
                "Invalid inviter identifier.",
                nameof(ownerId));
        }

        if (!recipients.TryNormalize(
                recipientEmail,
                out var email,
                out var normalizedEmail))
        {
            throw new ArgumentException(
                "Invalid recipient email address.",
                nameof(recipientEmail));
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var generatedToken = tokens.GenerateToken();

        var invitation = new WorkspaceInvitation
        {
            WorkspaceId = workspaceId,
            InvitedByUserId = ownerId,
            RecipientEmail = email,
            NormalizedRecipientEmail = normalizedEmail,
            TokenHash = tokens.HashToken(generatedToken),
            CreatedAt = now,
            ExpiresAt = now.AddHours(
                options.Value.ExpirationHours)
        };

        token = generatedToken;

        return invitation;
    }
}
