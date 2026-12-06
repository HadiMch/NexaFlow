using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationPreviewService(
    AppDbContext db,
    WorkspaceInvitationVerificationService verification,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceInvitationPreviewDto?> PreviewAsync(
        Guid invitationId,
        string? userId,
        string? token,
        CancellationToken ct = default)
    {
        var invitation = await verification.VerifyAsync(
            invitationId, userId, token, ct);

        if (invitation is null ||
            invitation.InvitedByUserId == userId)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return await db.WorkspaceInvitations
            .AsNoTracking()
            .Where(item =>
                item.Id == invitation.Id &&
                item.ConcurrencyStamp ==
                    invitation.ConcurrencyStamp &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.RevokedAt == null &&
                db.Users.Any(user =>
                    user.Id == userId &&
                    user.IsActive &&
                    user.EmailConfirmed &&
                    user.NormalizedEmail ==
                        item.NormalizedRecipientEmail) &&
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.UserId == item.InvitedByUserId &&
                    member.Role == WorkspaceRole.Owner &&
                    member.User.IsActive &&
                    member.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active))
            .Select(item => new WorkspaceInvitationPreviewDto(
                item.Id,
                item.Workspace.Name,
                item.ExpiresAt,
                db.WorkspaceMemberships.Any(member =>
                    member.WorkspaceId == item.WorkspaceId &&
                    member.UserId == userId)))
            .SingleOrDefaultAsync(ct);
    }
}
