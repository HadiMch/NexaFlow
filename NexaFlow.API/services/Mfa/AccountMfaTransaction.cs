using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaTransaction(AppDbContext db)
{
    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "MFA requires an independent transaction " +
                "without pending database changes.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var committed = false;

        try
        {
            var result = await operation(ct);

            await db.SaveChangesAsync(ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            committed = true;

            return result;
        }
        finally
        {
            if (!committed)
            {
                try
                {
                    await transaction.RollbackAsync(
                        CancellationToken.None);
                }
                finally
                {
                    db.ChangeTracker.Clear();
                }
            }
        }
    }
}
