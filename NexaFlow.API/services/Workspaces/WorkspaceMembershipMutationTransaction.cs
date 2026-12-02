using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceMembershipMutationTransaction(
    AppDbContext db)
{
    public async Task<T> ExecuteAsync<T>(
        Guid workspaceId,
        string actorUserId,
        Func<Task<T>> mutation,
        T rejected,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Membership mutations require an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        try
        {
            var ownerLock =
                new WorkspaceInvitationOwnerLockService(db);

            if (!await ownerLock.AcquireAsync(
                    workspaceId, actorUserId, ct))
            {
                return rejected;
            }

            var result = await mutation();

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            return result;
        }
        catch (Exception exception)
            when (WorkspaceOwnershipTransferDatabaseExceptionClassifier
                .IsConflict(exception))
        {
            return rejected;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
