using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationService(
    AppDbContext db,
    WorkspaceInvitationOwnerLockService owners,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceOwnershipTransferCancellationResult>
        CancelAsync(
            Guid workspaceId,
            Guid transferId,
            string? ownerId,
            Guid sessionId,
            CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (workspaceId == Guid.Empty ||
            transferId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation.IsValidUserId(ownerId))
        {
            return WorkspaceOwnershipTransferCancellationResult.InvalidRequest;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Transfer cancellation requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        try
        {
            if (!await owners.AcquireAsync(
                    workspaceId, ownerId!, ct))
            {
                return WorkspaceOwnershipTransferCancellationResult.Forbidden;
            }

            if (!await new WorkspaceOwnershipTransferSessionGuard(
                    db, timeProvider)
                .AcquireAsync(sessionId, ownerId, ct))
            {
                return WorkspaceOwnershipTransferCancellationResult.Forbidden;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var stamp = Guid.NewGuid();

            var affected = await db.WorkspaceOwnershipTransfers
                .Where(item =>
                    item.Id == transferId &&
                    item.WorkspaceId == workspaceId &&
                    item.AcceptedAt == null &&
                    item.DeclinedAt == null &&
                    item.CancelledAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.CancelledAt,
                        item => (DateTime?)(
                            now >= item.CreatedAt
                                ? now : item.CreatedAt))
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        stamp),
                    ct);

            if (affected != 1)
            {
                return WorkspaceOwnershipTransferCancellationResult.Unavailable;
            }

            ct.ThrowIfCancellationRequested();

            var cancelledAt = await db.WorkspaceOwnershipTransfers
                .AsNoTracking()
                .Where(item =>
                    item.Id == transferId &&
                    item.WorkspaceId == workspaceId)
                .Select(item => item.CancelledAt)
                .SingleAsync(ct);

            new WorkspaceOwnershipTransferAuditWriter(db).Add(
                workspaceId,
                transferId,
                ownerId!,
                WorkspaceOwnershipTransferAuditType.Cancelled,
                sessionId,
                cancelledAt!.Value);

            await db.SaveChangesAsync(ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            return WorkspaceOwnershipTransferCancellationResult.Cancelled;
        }
        catch (Exception exception)
            when (WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(exception))
        {
            return WorkspaceOwnershipTransferCancellationResult.Conflict;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
