using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.DTOs.Account;

namespace NexaFlow.API.Services.Account;

public sealed class EmailChangeConfirmationService(
    AppDbContext db,
    EmailChangeConfirmationValidator validator,
    EmailChangeRequestConsumer requestConsumer,
    EmailChangeIdentityUpdater identityUpdater,
    AccountSecurityNotificationOutboxWriter outboxWriter,
    AccountVerificationInvalidationService invalidation)
{
    public async Task<EmailChangeConfirmationResult> ConfirmAsync(
        string userId,
        ConfirmEmailChangeDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new(
                EmailChangeConfirmationStatus.InactiveAccount);
        }

        if (!Guid.TryParse(
                request.RequestId,
                out var requestId) ||
            requestId == Guid.Empty)
        {
            return new(
                EmailChangeConfirmationStatus.InvalidVerification);
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var committed = false;

        try
        {
            var user = await db.Users
                .SingleOrDefaultAsync(
                    item => item.Id == userId,
                    cancellationToken);

            if (user is null)
            {
                return new(
                    EmailChangeConfirmationStatus.InactiveAccount);
            }

            // Refresh any account already tracked by Identity.
            await db.Entry(user)
                .ReloadAsync(cancellationToken);

            if (db.Entry(user).State == EntityState.Detached ||
                !user.IsActive)
            {
                return new(
                    EmailChangeConfirmationStatus.InactiveAccount);
            }

            var pendingRequest =
                await db.PendingEmailChanges
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        item =>
                            item.Id == requestId &&
                            item.UserId == userId,
                        cancellationToken);

            if (pendingRequest is null)
            {
                return new(
                    EmailChangeConfirmationStatus.InvalidVerification);
            }

            var valid = await validator.ValidateAsync(
                user,
                pendingRequest,
                request.Token);

            if (!valid)
            {
                return new(
                    EmailChangeConfirmationStatus.InvalidVerification);
            }

            cancellationToken.ThrowIfCancellationRequested();

            var consumed = await requestConsumer.ConsumeAsync(
                pendingRequest,
                cancellationToken);

            if (!consumed)
            {
                return new(
                    EmailChangeConfirmationStatus.ConcurrentModification);
            }

            var updateStatus = await identityUpdater.UpdateAsync(
                user,
                pendingRequest,
                request.Token);

            if (updateStatus !=
                EmailChangeConfirmationStatus.Success)
            {
                return new(updateStatus);
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Persist the security notification within the same
            // transaction as the account identity update.
            await invalidation.InvalidateAsync(
                user.Id,
                cancellationToken,
                AccountSecurityEventType.EmailChanged);

            await outboxWriter.EnqueueEmailChangedAsync(
                pendingRequest,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            committed = true;

            return new(
                EmailChangeConfirmationStatus.Success);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(
                EmailChangeConfirmationStatus.ConcurrentModification);
        }
        catch (Exception exception)
            when (EmailChangeDatabaseExceptionClassifier
                .IsEmailUniquenessConflict(exception))
        {
            return new(
                EmailChangeConfirmationStatus.EmailUnavailable);
        }
        catch (Exception exception)
            when (EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception))
        {
            return new(
                EmailChangeConfirmationStatus.ConcurrentModification);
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