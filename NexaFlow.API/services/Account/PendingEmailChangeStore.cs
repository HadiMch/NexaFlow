using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using Npgsql;

namespace NexaFlow.API.Services.Account;

public sealed class PendingEmailChangeStore(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> ReplaceAsync(
        PendingEmailChange request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var existingRequests =
                await db.PendingEmailChanges
                    .Where(item =>
                        item.UserId == request.UserId &&
                        item.ConsumedAt == null &&
                        item.CancelledAt == null)
                    .ToListAsync(cancellationToken);

            var now = timeProvider.GetUtcNow().UtcDateTime;

            foreach (var existing in existingRequests)
            {
                existing.CancelledAt = now;
                existing.ConcurrencyStamp = Guid.NewGuid();
            }

            await db.SaveChangesAsync(cancellationToken);

            db.PendingEmailChanges.Add(request);

            await db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            db.ChangeTracker.Clear();

            return false;
        }
        catch (DbUpdateException exception)
            when (IsActiveRequestConflict(exception))
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            db.ChangeTracker.Clear();

            return false;
        }
    }

    public async Task<bool> CancelAsync(
        Guid requestId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var concurrencyStamp = Guid.NewGuid();

        var affectedRows = await db.PendingEmailChanges
            .Where(request =>
                request.Id == requestId &&
                request.UserId == userId &&
                request.ConsumedAt == null &&
                request.CancelledAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        request => request.CancelledAt,
                        (DateTime?)now)
                    .SetProperty(
                        request => request.ConcurrencyStamp,
                        concurrencyStamp),
                cancellationToken);

        return affectedRows == 1;
    }

    private static bool IsActiveRequestConflict(
        DbUpdateException exception)
    {
        return exception.InnerException
            is PostgresException postgresException &&
            postgresException.SqlState ==
                PostgresErrorCodes.UniqueViolation &&
            postgresException.ConstraintName ==
                "UX_PendingEmailChanges_ActiveUser";
    }
}