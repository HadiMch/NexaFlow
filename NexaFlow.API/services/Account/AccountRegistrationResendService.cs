using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationResendService(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    AccountRegistrationTokenService tokens,
    PendingAccountRegistrationFactory registrations,
    AccountRegistrationRequestReplacementService replacement,
    AccountRegistrationDeliveryCancellationService cancellation,
    AccountRegistrationDeliveryWriter deliveries,
    IOptions<AccountRegistrationOptions> options,
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions,
    TimeProvider timeProvider)
{
    public async Task<AccountRegistrationResendStatus> ResendAsync(
        ResendRegistrationVerificationDto request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ct.ThrowIfCancellationRequested();

        if (!options.Value.Enabled ||
            !deliveryOptions.Value.Enabled)
        {
            return AccountRegistrationResendStatus.Unavailable;
        }

        if (!AccountRegistrationValidation.IsValidEmail(request.Email))
        {
            return AccountRegistrationResendStatus.InvalidRequest;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Registration resend requires an independent operation.");
        }

        var normalizedEmail =
            users.NormalizeEmail(request.Email.Trim());

        try
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable, ct);

            var user = await db.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.NormalizedEmail == normalizedEmail,
                    ct);

            if (user is null)
            {
                return AccountRegistrationResendStatus.Accepted;
            }

            var registration =
                await db.PendingAccountRegistrations
                    .AsNoTracking()
                    .SingleOrDefaultAsync(item =>
                        item.UserId == user.Id &&
                        item.ConsumedAt == null &&
                        item.CancelledAt == null,
                        ct);

            if (registration is null ||
                !AccountRegistrationResendEligibility.IsEligible(
                    user,
                    registration,
                    options.Value,
                    timeProvider.GetUtcNow().UtcDateTime))
            {
                return AccountRegistrationResendStatus.Accepted;
            }

            if (!await replacement.CancelAsync(
                    registration, ct))
            {
                return AccountRegistrationResendStatus.Accepted;
            }

            await cancellation.CancelAsync(user.Id, ct);

            var token = tokens.GenerateToken();

            var next = registrations.Create(
                user,
                registration.WorkspaceName,
                token);

            db.PendingAccountRegistrations.Add(next);

            deliveries.Enqueue(next, token);

            await db.SaveChangesAsync(ct);

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(
                CancellationToken.None);

            return AccountRegistrationResendStatus.Accepted;
        }
        catch (Exception exception)
            when (AccountRegistrationDatabaseExceptionClassifier
                .IsReplacementConflict(exception))
        {
            ct.ThrowIfCancellationRequested();

            return AccountRegistrationResendStatus.Accepted;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
