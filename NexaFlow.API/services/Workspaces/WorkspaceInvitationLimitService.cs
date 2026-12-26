using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationLimitService(
    AppDbContext db,
    IOptions<WorkspaceInvitationOptions> options)
{
    public Task<bool> IsCoolingDownAsync(
        Guid workspaceId,
        string normalizedEmail,
        DateTime now,
        CancellationToken ct)
    {
        var cutoff = now.AddMinutes(
            -options.Value.ResendCooldownMinutes);

        return db.WorkspaceInvitations
            .AsNoTracking()
            .AnyAsync(item =>
                item.WorkspaceId == workspaceId &&
                item.NormalizedRecipientEmail == normalizedEmail &&
                item.CreatedAt > cutoff,
                ct);
    }

    public async Task<bool> HasCapacityAsync(
        Guid workspaceId,
        string normalizedEmail,
        DateTime now,
        CancellationToken ct)
    {
        var pendingCount = await db.WorkspaceInvitations
            .AsNoTracking()
            .CountAsync(item =>
                item.WorkspaceId == workspaceId &&
                item.NormalizedRecipientEmail != normalizedEmail &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.RevokedAt == null &&
                item.ExpiresAt > now,
                ct);

        return pendingCount <
            options.Value.MaximumPendingPerWorkspace;
    }
}
