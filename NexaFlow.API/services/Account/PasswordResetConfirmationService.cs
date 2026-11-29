using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.DTOs.Account;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetConfirmationService(
    AppDbContext db,
    PasswordResetConfirmationValidator validator,
    PasswordResetRequestConsumer consumer,
    PasswordResetIdentityUpdater identityUpdater,
    AccountVerificationInvalidationService invalidation,
    AccountSecurityNotificationOutboxWriter outboxWriter)
{
    public async Task<PasswordResetConfirmationResult> ConfirmAsync(
        ConfirmPasswordResetDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "Password reset confirmation requires its own transaction.");
        }

        if (db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Password reset confirmation requires " +
                "a database context without pending changes.");
        }

        if (!PasswordResetConfirmationInputValidator.TryGetRequestId(
                request,
                out var requestId))
        {
            return new(
                PasswordResetConfirmationStatus.InvalidVerification);
        }

        if (string.IsNullOrWhiteSpace(request.Token) ||
            request.Token.Length >
                AccountVerificationTokenService.MaxEncodedTokenLength)
        {
            return new(
                PasswordResetConfirmationStatus.InvalidVerification);
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var committed = false;

        try
        {
            var pendingRequest =
                await db.PendingPasswordResets
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        item => item.Id == requestId,
                        cancellationToken);

            if (pendingRequest is null)
            {
                return new(
                    PasswordResetConfirmationStatus.InvalidVerification);
            }

            var user = await db.Users
                .SingleOrDefaultAsync(
                    item => item.Id == pendingRequest.UserId,
                    cancellationToken);

            if (user is null)
            {
                return new(
                    PasswordResetConfirmationStatus.InvalidVerification);
            }

            await db.Entry(user).ReloadAsync(cancellationToken);

            if (db.Entry(user).State == EntityState.Detached ||
                !await validator.ValidateAsync(
                    user,
                    pendingRequest,
                    request.Token))
            {
                return new(
                    PasswordResetConfirmationStatus.InvalidVerification);
            }

            if (!PasswordResetConfirmationInputValidator
                    .HasValidPassword(request))
            {
                return new(
                    PasswordResetConfirmationStatus.InvalidPassword);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (!await consumer.ConsumeAsync(
                    pendingRequest,
                    cancellationToken))
            {
                return new(
                    PasswordResetConfirmationStatus.ConcurrentModification);
            }

            var status = await identityUpdater.UpdateAsync(
                user,
                request.Token,
                request.NewPassword);

            if (status != PasswordResetConfirmationStatus.Success)
            {
                return new(status);
            }

            cancellationToken.ThrowIfCancellationRequested();

            await invalidation.InvalidateAsync(
                user.Id,
                cancellationToken,
                AccountSecurityEventType.PasswordResetCompleted);

            cancellationToken.ThrowIfCancellationRequested();

            await outboxWriter.EnqueuePasswordResetAsync(
                pendingRequest,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            committed = true;

            return new(PasswordResetConfirmationStatus.Success);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(
                PasswordResetConfirmationStatus.ConcurrentModification);
        }
        catch (Exception exception)
            when (PasswordResetDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception))
        {
            return new(
                PasswordResetConfirmationStatus.ConcurrentModification);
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
