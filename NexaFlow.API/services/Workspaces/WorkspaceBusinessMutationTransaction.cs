using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceBusinessMutationTransaction(
    AppDbContext db)
{
    internal async Task<T> ExecuteAsync<T>(
        Guid workspaceId,
        Func<Task<T>> mutation,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Business mutations require an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, ct);

        try
        {
            var lifecycle = new WorkspaceLifecycleLockService(db);

            if (!await lifecycle.AcquireActiveAsync(workspaceId, ct))
            {
                throw new BadHttpRequestException(
                    "Workspace access denied.",
                    StatusCodes.Status403Forbidden);
            }

            var result = await mutation();

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            return result;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
