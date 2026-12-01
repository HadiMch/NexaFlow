using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationRevocationService(
    AppDbContext db,
    WorkspaceInvitationOwnerLockService owners,
    WorkspaceInvitationDeliveryCancellationService deliveries,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceInvitationRevocationResult> RevokeAsync(
        Guid workspaceId,
        Guid invitationId,
        string? ownerId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (workspaceId == Guid.Empty ||
            invitationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(ownerId) ||
            ownerId.Length > 450 ||
            ownerId.Any(char.IsControl))
        {
            return WorkspaceInvitationRevocationResult.InvalidRequest;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Invitation revocation requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        try
        {
            if (!await owners.AcquireAsync(
                    workspaceId, ownerId, ct))
            {
                return WorkspaceInvitationRevocationResult.Forbidden;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var stamp = Guid.NewGuid();

            var affected = await db.WorkspaceInvitations
                .Where(item =>
                    item.Id == invitationId &&
                    item.WorkspaceId == workspaceId &&
                    item.AcceptedAt == null &&
                    item.DeclinedAt == null &&
                    item.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.RevokedAt,
                            item => (DateTime?)(
                                now >= item.CreatedAt
                                    ? now
                                    : item.CreatedAt))
                        .SetProperty(
                            item => item.ConcurrencyStamp,
                            stamp),
                    ct);

            if (affected != 1)
            {
                return WorkspaceInvitationRevocationResult.Unavailable;
            }

            await deliveries.CancelAsync(invitationId, now, ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            return WorkspaceInvitationRevocationResult.Revoked;
        }
        catch (Exception exception)
            when (WorkspaceInvitationDatabaseExceptionClassifier
                .IsConflict(exception))
        {
            return WorkspaceInvitationRevocationResult.Conflict;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
