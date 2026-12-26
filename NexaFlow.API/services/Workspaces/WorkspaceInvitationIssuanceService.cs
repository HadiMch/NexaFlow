using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationIssuanceService(
    AppDbContext db,
    WorkspaceInvitationRecipientService recipients,
    WorkspaceInvitationFactory factory,
    WorkspaceInvitationEligibilityService eligibility,
    WorkspaceInvitationOwnerLockService owners,
    WorkspaceInvitationLimitService limits,
    WorkspaceInvitationReplacementService replacement,
    WorkspaceInvitationDeliveryWriter deliveries,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceInvitationIssuanceResult> IssueAsync(
        Guid workspaceId,
        string ownerId,
        string? recipientEmail,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (workspaceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(ownerId) ||
            ownerId.Length > 450 ||
            ownerId.Any(char.IsControl) ||
            !recipients.TryNormalize(
                recipientEmail,
                out var email,
                out var normalizedEmail))
        {
            return WorkspaceInvitationIssuanceResult.InvalidRequest;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Invitation issuance requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        var committed = false;

        try
        {
            if (!await owners.AcquireAsync(
                    workspaceId, ownerId, ct))
            {
                return WorkspaceInvitationIssuanceResult.Forbidden;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (await eligibility.IsExistingMemberAsync(
                    workspaceId, normalizedEmail, ct) ||
                await limits.IsCoolingDownAsync(
                    workspaceId, normalizedEmail, now, ct) ||
                !await limits.HasCapacityAsync(
                    workspaceId, normalizedEmail, now, ct))
            {
                return WorkspaceInvitationIssuanceResult.Suppressed;
            }

            await replacement.RevokePreviousAsync(
                workspaceId, normalizedEmail, now, ct);

            var invitation = factory.Create(
                workspaceId,
                ownerId,
                email,
                out var token);

            db.WorkspaceInvitations.Add(invitation);

            deliveries.Enqueue(invitation, token);

            await db.SaveChangesAsync(ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            committed = true;

            return WorkspaceInvitationIssuanceResult.Created;
        }
        catch (Exception exception)
            when (WorkspaceInvitationDatabaseExceptionClassifier
                .IsConflict(exception))
        {
            return WorkspaceInvitationIssuanceResult.Conflict;
        }
        finally
        {
            if (!committed)
            {
                db.ChangeTracker.Clear();
            }
        }
    }
}
