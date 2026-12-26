using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseService(
    AppDbContext db,
    WorkspaceOwnershipTransferVerificationService verification,
    WorkspaceOwnershipTransferLockService locks,
    WorkspaceOwnershipTransferConsumptionService consumption,
    WorkspaceOwnershipTransferRoleService roles,
    WorkspaceOwnershipTransferInvitationService invitations,
    TimeProvider timeProvider)
{
    internal async Task<WorkspaceOwnershipTransferResponseResult>
        RespondAsync(
            Guid transferId,
            string? recipientId,
            bool accept,
            CancellationToken ct,
            string? expectedSecurityStamp,
            Guid sessionId)
    {
        ct.ThrowIfCancellationRequested();

        if (transferId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation
                .IsValidUserId(recipientId))
        {
            return WorkspaceOwnershipTransferResponseResult.InvalidRequest;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Ownership response requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        try
        {
            var transfer = await verification.VerifyAsync(
                transferId, recipientId, ct);

            if (transfer is null ||
                !await locks.AcquireAsync(
                    transfer.WorkspaceId,
                    transfer.RequestedByUserId,
                    transfer.RecipientUserId,
                    ct))
            {
                return WorkspaceOwnershipTransferResponseResult.Unavailable;
            }

            transfer = await verification.VerifyAsync(
                transferId, recipientId, ct);

            if (transfer is null)
            {
                return WorkspaceOwnershipTransferResponseResult.Unavailable;
            }

            var authorization =
                new WorkspaceOwnershipTransferAuthorizationService(
                    db, timeProvider);

            var authorized = accept
                ? await authorization.AuthorizeSensitiveOperationAsync(
                    recipientId!, expectedSecurityStamp, sessionId, ct)
                : await authorization.AuthorizeSessionAsync(
                    recipientId, sessionId, ct);

            if (!authorized)
            {
                return WorkspaceOwnershipTransferResponseResult.Unavailable;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (!await consumption.ConsumeAsync(
                    transfer, accept, now, ct))
            {
                return WorkspaceOwnershipTransferResponseResult.Conflict;
            }

            if (accept)
            {
                var acceptance =
                    new WorkspaceOwnershipTransferAcceptanceService(
                        roles, invitations);

                if (!await acceptance.ApplyAsync(transfer, now, ct))
                {
                    return WorkspaceOwnershipTransferResponseResult.Conflict;
                }
            }

            ct.ThrowIfCancellationRequested();

            new WorkspaceOwnershipTransferAuditWriter(db).Add(
                transfer.WorkspaceId,
                transfer.Id,
                recipientId!,
                accept
                    ? WorkspaceOwnershipTransferAuditType.Accepted
                    : WorkspaceOwnershipTransferAuditType.Declined,
                sessionId,
                now);

            await db.SaveChangesAsync(ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            return accept
                ? WorkspaceOwnershipTransferResponseResult.Accepted
                : WorkspaceOwnershipTransferResponseResult.Declined;
        }
        catch (Exception exception)
            when (WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(exception))
        {
            return WorkspaceOwnershipTransferResponseResult.Conflict;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
