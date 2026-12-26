using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationCleanupService(
    AppDbContext db,
    IOptions<AccountRegistrationOptions> options,
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions,
    TimeProvider timeProvider,
    IAccountProfilePhotoStorage photoStorage,
    ILogger<AccountRegistrationCleanupService> logger)
{
    public async Task<bool> DeleteEligibleAccountAsync(
        string userId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 450)
        {
            throw new ArgumentException(
                "A valid account identifier is required.",
                nameof(userId));
        }

        if (!options.Value.Enabled ||
            !deliveryOptions.Value.Enabled)
        {
            return false;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration cleanup requires an independent operation.");
        }

        try
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, ct);

            var now = timeProvider.GetUtcNow().UtcDateTime;

            var photoId = await db.Users
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => user.ProfilePhotoId)
                .SingleOrDefaultAsync(ct);

            var deleted =
                await AccountRegistrationCleanupEligibility
                    .Query(
                        db,
                        now,
                        options.Value.UnverifiedAccountRetentionHours)
                    .Where(user => user.Id == userId)
                    .ExecuteDeleteAsync(ct);

            if (deleted != 1)
            {
                return false;
            }

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            if (photoId is Guid removedPhotoId)
            {
                try
                {
                    await photoStorage.DeleteAsync(
                        removedPhotoId,
                        CancellationToken.None);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(
                        "Abandoned registration photo cleanup failed for {PhotoId}. Exception type: {ExceptionType}.",
                        removedPhotoId,
                        exception.GetType().Name);
                }
            }

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            ct.ThrowIfCancellationRequested();
            return false;
        }
        catch (Exception exception)
            when (EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception))
        {
            ct.ThrowIfCancellationRequested();
            return false;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    public async Task<int> DeleteExpiredAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!options.Value.Enabled ||
            !deliveryOptions.Value.Enabled)
        {
            return 0;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration cleanup requires an independent operation.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var candidates =
            await AccountRegistrationCleanupEligibility
                .Query(
                    db,
                    now,
                    options.Value.UnverifiedAccountRetentionHours)
                .OrderBy(user => user.CreatedAt)
                .ThenBy(user => user.Id)
                .Take(deliveryOptions.Value.BatchSize)
                .Select(user => user.Id)
                .ToListAsync(ct);

        var deleted = 0;

        foreach (var userId in candidates)
        {
            ct.ThrowIfCancellationRequested();

            if (await DeleteEligibleAccountAsync(userId, ct))
            {
                deleted++;
            }
        }

        return deleted;
    }
}
