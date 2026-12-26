using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationResponseService(
    AppDbContext db,
    WorkspaceInvitationVerificationService verification,
    WorkspaceInvitationResponseLockService locks,
    WorkspaceInvitationDeliveryCancellationService deliveries,
    TimeProvider timeProvider)
{
    public async Task<WorkspaceInvitationResponseResult> RespondAsync(
        Guid invitationId,
        string? userId,
        string? token,
        bool accept,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Invitation response requires an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        var committed = false;

        try
        {
            var invitation = await verification.VerifyAsync(
                invitationId, userId, token, ct);

            if (invitation is null ||
                invitation.InvitedByUserId == userId)
            {
                return WorkspaceInvitationResponseResult
                    .InvalidInvitation;
            }

            if (!await locks.AcquireAsync(
                    invitation.Id,
                    invitation.WorkspaceId,
                    invitation.InvitedByUserId,
                    userId!,
                    ct))
            {
                return WorkspaceInvitationResponseResult
                    .InvalidInvitation;
            }

            invitation = await verification.VerifyAsync(
                invitationId, userId, token, ct);

            if (invitation is null)
            {
                return WorkspaceInvitationResponseResult
                    .InvalidInvitation;
            }

            if (accept &&
                await db.WorkspaceMemberships
                    .AsNoTracking()
                    .AnyAsync(member =>
                        member.WorkspaceId == invitation.WorkspaceId &&
                        member.UserId == userId,
                        ct))
            {
                return WorkspaceInvitationResponseResult.AlreadyMember;
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (now < invitation.CreatedAt ||
                now >= invitation.ExpiresAt)
            {
                return WorkspaceInvitationResponseResult
                    .InvalidInvitation;
            }

            var stamp = Guid.NewGuid();

            var affected = await db.WorkspaceInvitations
                .Where(item =>
                    item.Id == invitation.Id &&
                    item.ConcurrencyStamp ==
                        invitation.ConcurrencyStamp &&
                    item.AcceptedAt == null &&
                    item.DeclinedAt == null &&
                    item.RevokedAt == null &&
                    item.CreatedAt <= now &&
                    item.ExpiresAt > now)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            item => item.AcceptedAt,
                            accept ? (DateTime?)now : null)
                        .SetProperty(
                            item => item.AcceptedByUserId,
                            accept ? userId : null)
                        .SetProperty(
                            item => item.DeclinedAt,
                            accept ? null : (DateTime?)now)
                        .SetProperty(
                            item => item.ConcurrencyStamp,
                            stamp),
                    ct);

            if (affected != 1)
            {
                return WorkspaceInvitationResponseResult.Conflict;
            }

            if (accept)
            {
                db.WorkspaceMemberships.Add(
                    new WorkspaceMembership
                    {
                        WorkspaceId = invitation.WorkspaceId,
                        UserId = userId!,
                        Role = WorkspaceRole.Member,
                        CreatedAt = now
                    });

                await db.SaveChangesAsync(ct);
            }

            await deliveries.CancelAsync(
                invitation.Id, now, ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            committed = true;

            return accept
                ? WorkspaceInvitationResponseResult.Accepted
                : WorkspaceInvitationResponseResult.Declined;
        }
        catch (Exception exception)
            when (WorkspaceInvitationDatabaseExceptionClassifier
                .IsConflict(exception))
        {
            return WorkspaceInvitationResponseResult.Conflict;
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
