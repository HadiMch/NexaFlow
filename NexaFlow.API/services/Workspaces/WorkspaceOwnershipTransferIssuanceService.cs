using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceService(
    AppDbContext db,
    WorkspaceOwnershipTransferEligibilityService eligibility,
    WorkspaceOwnershipTransferLockService locks,
    WorkspaceOwnershipTransferFactory factory,
    TimeProvider timeProvider)
{
    internal async Task<WorkspaceOwnershipTransferIssuanceResult> IssueAsync(
        Guid workspaceId,
        string? ownerId,
        string? recipientId,
        CancellationToken ct,
        string? expectedSecurityStamp,
        Guid sessionId)
    {
        ct.ThrowIfCancellationRequested();

        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(workspaceId, ownerId, recipientId))
        {
            return new(WorkspaceOwnershipTransferIssuanceStatus.InvalidRequest);
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Ownership transfer requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        try
        {
            if (!await locks.AcquireAsync(
                    workspaceId, ownerId!, recipientId!, ct) ||
                !await eligibility.IsEligibleAsync(
                    workspaceId, ownerId, recipientId, ct))
            {
                return new(WorkspaceOwnershipTransferIssuanceStatus.Forbidden);
            }

            var authorization =
                new WorkspaceOwnershipTransferAuthorizationService(
                    db, timeProvider);

            if (!await authorization.AuthorizeSensitiveOperationAsync(
                    ownerId!, expectedSecurityStamp, sessionId, ct))
            {
                return new(
                    WorkspaceOwnershipTransferIssuanceStatus.Forbidden);
            }

            var pending = await db.WorkspaceOwnershipTransfers
                .AsNoTracking()
                .AnyAsync(item =>
                    item.WorkspaceId == workspaceId &&
                    item.AcceptedAt == null &&
                    item.DeclinedAt == null &&
                    item.CancelledAt == null,
                    ct);

            if (pending)
            {
                return new(
                    WorkspaceOwnershipTransferIssuanceStatus.PendingTransferExists);
            }

            var transfer = factory.Create(
                workspaceId, ownerId!, recipientId!);

            db.WorkspaceOwnershipTransfers.Add(transfer);

            new WorkspaceOwnershipTransferAuditWriter(db).Add(
                workspaceId,
                transfer.Id,
                ownerId!,
                WorkspaceOwnershipTransferAuditType.Requested,
                sessionId,
                transfer.CreatedAt);

            var recipientEmail = await db.Users
                .AsNoTracking()
                .Where(user =>
                    user.Id == recipientId &&
                    user.IsActive &&
                    user.EmailConfirmed)
                .Select(user => user.Email)
                .SingleOrDefaultAsync(ct);

            if (recipientEmail is not null &&
                EmailAddressValidator.IsValid(recipientEmail))
            {
                await new AccountSecurityNotificationOutboxWriter(
                        db, timeProvider)
                    .EnqueueWorkspaceOwnershipRequestedAsync(
                        transfer.Id,
                        recipientId!,
                        recipientEmail,
                        ct);
            }

            await db.SaveChangesAsync(ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            return new(
                WorkspaceOwnershipTransferIssuanceStatus.Created,
                transfer.Id,
                transfer.ExpiresAt);
        }
        catch (Exception exception)
            when (WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(exception))
        {
            return new(WorkspaceOwnershipTransferIssuanceStatus.Conflict);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
