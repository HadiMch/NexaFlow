using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class PendingEmailChangeStore(
    AppDbContext db,
    TimeProvider timeProvider)
{
    internal Task<bool> ReplaceAsync(
        PendingEmailChange request,
        CancellationToken cancellationToken = default)
    {
        return ReplaceCoreAsync(
            request,
            expectedSecurityStamp: null,
            cancellationToken);
    }

    public Task<bool> ReplaceForAccountAsync(
        PendingEmailChange request,
        string expectedSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            expectedSecurityStamp);

        return ReplaceCoreAsync(
            request,
            expectedSecurityStamp,
            cancellationToken);
    }

    private async Task<bool> ReplaceCoreAsync(
        PendingEmailChange request,
        string? expectedSecurityStamp,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Email change replacement requires an independent " +
                "transaction without pending database changes.");
        }

        if (request.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.UserId) ||
            request.ConsumedAt is not null ||
            request.CancelledAt is not null)
        {
            throw new ArgumentException(
                "A valid unused email change request is required.",
                nameof(request));
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var committed = false;

        try
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (request.ExpiresAt <= now)
            {
                return false;
            }

            if (expectedSecurityStamp is not null)
            {
                var validator =
                    new AccountVerificationStateValidator(db);

                if (!await validator.IsCurrentAsync(
                        request.UserId,
                        request.OriginalEmail,
                        expectedSecurityStamp,
                        cancellationToken))
                {
                    return false;
                }
            }

            var existingRequests = await db.PendingEmailChanges
                .Where(item =>
                    item.UserId == request.UserId &&
                    item.ConsumedAt == null &&
                    item.CancelledAt == null)
                .ToListAsync(cancellationToken);

            foreach (var existing in existingRequests)
            {
                existing.CancelledAt =
                    now < existing.CreatedAt
                        ? existing.CreatedAt
                        : now;

                existing.ConcurrencyStamp = Guid.NewGuid();
            }

            await db.SaveChangesAsync(cancellationToken);

            db.PendingEmailChanges.Add(request);

            await db.SaveChangesAsync(cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            committed = true;

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (Exception exception)
            when (EmailChangeReplacementExceptionClassifier
                .IsConflict(exception))
        {
            return false;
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
}
