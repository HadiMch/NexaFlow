using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationVerificationService(
    AppDbContext db,
    WorkspaceInvitationTokenService tokens,
    WorkspaceInvitationRecipientVerificationService recipients,
    WorkspaceInvitationEligibilityService eligibility,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceInvitation?> VerifyAsync(
        Guid invitationId,
        string? userId,
        string? token,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (invitationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 450 ||
            userId.Any(char.IsControl) ||
            string.IsNullOrWhiteSpace(token) ||
            !tokens.IsValidToken(token))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var invitation = await db.WorkspaceInvitations
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.Id == invitationId &&
                item.Workspace.LifecycleStatus ==
                    WorkspaceLifecycleStatus.Active &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.RevokedAt == null,
                ct);

        if (invitation is null ||
            !tokens.MatchesToken(token, invitation.TokenHash))
        {
            return null;
        }

        if (!await recipients.IsEligibleAsync(
                userId,
                invitation.NormalizedRecipientEmail,
                ct))
        {
            return null;
        }

        if (!await eligibility.IsAuthorizedAsync(
                invitation.WorkspaceId,
                invitation.InvitedByUserId,
                ct))
        {
            return null;
        }

        return invitation;
    }
}
