using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class PendingPasswordResetStore(
    AppDbContext db,
    TimeProvider timeProvider)
{
    internal Task<bool> ReplaceAsync(
        PendingPasswordReset request,
        CancellationToken cancellationToken = default)
    {
        return ReplaceCoreAsync(
            request,
            cooldown: null,
            expectedSecurityStamp: null,
            cancellationToken);
    }

    internal Task<bool> TryCreateAsync(
        PendingPasswordReset request,
        TimeSpan cooldown,
        CancellationToken cancellationToken = default)
    {
        PasswordResetThrottleService.ValidateCooldown(cooldown);

        return ReplaceCoreAsync(
            request,
            cooldown,
            expectedSecurityStamp: null,
            cancellationToken);
    }

    public Task<bool> TryCreateForAccountAsync(
        PendingPasswordReset request,
        string expectedSecurityStamp,
        TimeSpan cooldown,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            expectedSecurityStamp);

        PasswordResetThrottleService.ValidateCooldown(cooldown);

        return ReplaceCoreAsync(
            request,
            cooldown,
            expectedSecurityStamp,
            cancellationToken);
    }

    private async Task<bool> ReplaceCoreAsync(
        PendingPasswordReset request,
        TimeSpan? cooldown,
        string? expectedSecurityStamp,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Recovery request replacement requires an independent " +
                "transaction without pending database changes.");
        }

        if (request.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.UserId) ||
            request.ConsumedAt is not null ||
            request.CancelledAt is not null)
        {
            throw new ArgumentException(
                "A valid unused recovery request is required.",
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
                var accountState =
                    new PasswordResetAccountStateService(db);

                if (!await accountState.IsCurrentAsync(
                        request,
                        expectedSecurityStamp,
                        cancellationToken))
                {
                    return false;
                }
            }

            var previousRequests =
                await db.PendingPasswordResets
                    .Where(item =>
                        item.UserId == request.UserId &&
                        item.ConsumedAt == null &&
                        item.CancelledAt == null)
                    .ToListAsync(cancellationToken);

            if (cooldown.HasValue)
            {
                var throttle = new PasswordResetThrottleService(db);

                if (await throttle.IsThrottledAsync(
                        request.UserId,
                        previousRequests,
                        now,
                        cooldown.Value,
                        cancellationToken))
                {
                    return false;
                }
            }

            foreach (var previous in previousRequests)
            {
                previous.CancelledAt =
                    now < previous.CreatedAt
                        ? previous.CreatedAt
                        : now;

                previous.ConcurrencyStamp = Guid.NewGuid();
            }

            await db.SaveChangesAsync(cancellationToken);

            db.PendingPasswordResets.Add(request);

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
            when (PasswordResetDatabaseExceptionClassifier.IsReplacementConflict(exception))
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
}
