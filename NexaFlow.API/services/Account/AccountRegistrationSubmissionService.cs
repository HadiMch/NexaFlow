using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationSubmissionService(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    AccountRegistrationUserFactory userFactory,
    PendingAccountRegistrationFactory registrations,
    AccountRegistrationTokenService tokens,
    AccountRegistrationDeliveryWriter deliveries,
    IOptions<AccountRegistrationOptions> options,
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions)
{
    public async Task<AccountRegistrationSubmissionStatus>
        SubmitAsync(
            RegisterRequestDto request,
            CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!options.Value.Enabled ||
            !deliveryOptions.Value.Enabled)
        {
            return AccountRegistrationSubmissionStatus.Unavailable;
        }

        if (!AccountRegistrationValidation.IsValidRequest(request))
        {
            return AccountRegistrationSubmissionStatus.InvalidRequest;
        }

        if (db.Database.CurrentTransaction is not null ||
            db.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "Account registration requires an independent operation.");
        }

        var email = request.Email.Trim();

        try
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(ct);

            var normalizedEmail = users.NormalizeEmail(email);
            var normalizedUsername = users.NormalizeName(email);

            var exists = await db.Users
                .AsNoTracking()
                .AnyAsync(user =>
                    user.NormalizedEmail == normalizedEmail ||
                    user.NormalizedUserName == normalizedUsername,
                    ct);

            if (exists)
            {
                return AccountRegistrationSubmissionStatus.Accepted;
            }

            var user = userFactory.Create(email);

            var created = await users.CreateAsync(
                user, request.Password);

            ct.ThrowIfCancellationRequested();

            if (!created.Succeeded)
            {
                if (created.Errors.Any(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName"))
                {
                    return AccountRegistrationSubmissionStatus.Accepted;
                }

                return AccountRegistrationSubmissionStatus.InvalidRequest;
            }

            var token = tokens.GenerateToken();

            var registration = registrations.Create(
                user,
                request.WorkspaceName,
                token);

            db.PendingAccountRegistrations.Add(registration);

            deliveries.Enqueue(registration, token);

            await db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            return AccountRegistrationSubmissionStatus.Accepted;
        }
        catch (Exception exception)
            when (AccountRegistrationDatabaseExceptionClassifier
                .IsAccountUniquenessConflict(exception))
        {
            ct.ThrowIfCancellationRequested();

            return AccountRegistrationSubmissionStatus.Accepted;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
