using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationConfirmationService(
    AppDbContext db,
    AccountRegistrationConfirmationValidator validator,
    AccountRegistrationRequestConsumer consumer,
    AccountRegistrationIdentityUpdater identityUpdater,
    AccountRegistrationWorkspaceProvisioner provisioner,
    AccountRegistrationDeliveryCancellationService deliveries,
    AccountVerificationInvalidationService invalidation,
    AccountRegistrationTokenService tokens,
    IOptions<AccountRegistrationOptions> options,
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions,
    TimeProvider timeProvider)
{
    public async Task<AccountRegistrationConfirmationStatus>
        ConfirmAsync(
            ConfirmRegistrationRequestDto request,
            CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ct.ThrowIfCancellationRequested();

        if (!options.Value.Enabled ||
            !deliveryOptions.Value.Enabled)
        {
            return AccountRegistrationConfirmationStatus.Unavailable;
        }

        if (request.RequestId == Guid.Empty ||
            !tokens.IsValidToken(request.Token) ||
            !AccountRegistrationValidation.IsValidPassword(
                request.Password))
        {
            return AccountRegistrationConfirmationStatus
                .InvalidVerification;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration confirmation requires an independent operation.");
        }

        try
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, ct);

            var registration = await db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    item => item.Id == request.RequestId, ct);

            if (registration is null)
            {
                return AccountRegistrationConfirmationStatus
                    .InvalidVerification;
            }

            var user = await db.Users
                .SingleOrDefaultAsync(
                    item => item.Id == registration.UserId, ct);

            if (user is null)
            {
                return AccountRegistrationConfirmationStatus
                    .InvalidVerification;
            }

            await db.Entry(user).ReloadAsync(ct);

            if (db.Entry(user).State == EntityState.Detached ||
                user.CreatedAt > timeProvider.GetUtcNow().UtcDateTime ||
                user.CreatedAt <= timeProvider.GetUtcNow().UtcDateTime
                    .AddHours(-options.Value.UnverifiedAccountRetentionHours) ||
                !await validator.ValidateAsync(
                    user,
                    registration,
                    request.Token,
                    request.Password,
                    ct))
            {
                return AccountRegistrationConfirmationStatus
                    .InvalidVerification;
            }

            if (!await consumer.ConsumeAsync(registration, ct))
            {
                return AccountRegistrationConfirmationStatus
                    .ConcurrentModification;
            }

            var updated = await identityUpdater.UpdateAsync(
                user, registration, ct);

            if (updated !=
                AccountRegistrationConfirmationStatus.Success)
            {
                return updated;
            }

            if (!await provisioner.ProvisionAsync(
                    user, registration, ct))
            {
                return AccountRegistrationConfirmationStatus
                    .UpdateFailed;
            }

            await deliveries.CancelAsync(user.Id, ct);

            await invalidation.InvalidateAsync(user.Id, ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            return AccountRegistrationConfirmationStatus.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return AccountRegistrationConfirmationStatus
                .ConcurrentModification;
        }
        catch (Exception exception)
            when (EmailChangeDatabaseExceptionClassifier
                .IsConcurrencyConflict(exception))
        {
            return AccountRegistrationConfirmationStatus
                .ConcurrentModification;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
