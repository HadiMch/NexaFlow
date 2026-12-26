using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationReplacementService(
    AppDbContext db,
    WorkspaceInvitationDeliveryCancellationService deliveries)
{
    public async Task RevokePreviousAsync(
        Guid workspaceId,
        string normalizedEmail,
        DateTime now,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Invitation replacement requires a transaction.");
        }

        ct.ThrowIfCancellationRequested();

        var previous = await db.WorkspaceInvitations
            .Where(item =>
                item.WorkspaceId == workspaceId &&
                item.NormalizedRecipientEmail == normalizedEmail &&
                item.AcceptedAt == null &&
                item.DeclinedAt == null &&
                item.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var invitation in previous)
        {
            invitation.RevokedAt = now < invitation.CreatedAt
                ? invitation.CreatedAt
                : now;

            invitation.ConcurrencyStamp = Guid.NewGuid();
        }

        await db.SaveChangesAsync(ct);

        foreach (var invitation in previous)
        {
            await deliveries.CancelAsync(
                invitation.Id,
                now,
                ct);
        }
    }
}
