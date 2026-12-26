using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

internal sealed class AiConversationMutationTransaction(
    AppDbContext db)
{
    internal async Task<T> ExecuteAsync<T>(
        AiConversationScope scope,
        Func<Task<T>> mutation,
        T rejected,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "AI mutations require an independent transaction.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, ct);

        try
        {
            var authorization =
                new AiConversationAuthorizationLockService(db);

            if (!await authorization.AcquireAsync(scope, ct))
            {
                return rejected;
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
