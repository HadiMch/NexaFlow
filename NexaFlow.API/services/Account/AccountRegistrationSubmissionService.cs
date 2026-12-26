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
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions,
    ILogger<AccountRegistrationSubmissionService> logger,
    AlreadyRegisteredNotificationService alreadyRegistered)
{
    public async Task<AccountRegistrationSubmissionStatus>
        SubmitAsync(
            RegisterRequestDto request,
            CancellationToken ct = default,
            byte[]? profilePhoto = null,
            IAccountProfilePhotoStorage? photoStorage = null)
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
        Guid? createdPhotoId = null;
        var commitAttempted = false;

        try
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.ReadCommitted, ct);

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
                try
                {
                    if (!string.IsNullOrWhiteSpace(normalizedEmail))
                    {
                        var enqueued =
                            await alreadyRegistered.TryEnqueueAsync(
                                normalizedEmail, ct);

                        if (enqueued)
                        {
                            commitAttempted = true;
                            await transaction.CommitAsync(ct);
                        }
                    }
                }
                catch (Exception exception)
                    when (exception is DbUpdateException or
                        System.Data.Common.DbException)
                {
                    ct.ThrowIfCancellationRequested();

                    logger.LogWarning(
                        "Registration information notification could not be queued.");
                }

                return AccountRegistrationSubmissionStatus.Accepted;
            }

            var user = userFactory.Create(
                email,
                request.DisplayName);

            if (profilePhoto is not null)
            {
                if (photoStorage is null)
                {
                    throw new InvalidOperationException(
                        "Profile photo storage is required.");
                }

                var photoId = Guid.NewGuid();
                createdPhotoId = photoId;

                await photoStorage.SaveAsync(
                    photoId, profilePhoto, ct);

                user.ProfilePhotoId = photoId;
                user.ProfilePhotoUpdatedAt = DateTime.UtcNow;
            }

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
                AccountRegistrationValidation.NormalizeWorkspaceName(
                    request.WorkspaceName),
                token);

            db.PendingAccountRegistrations.Add(registration);

            deliveries.Enqueue(registration, token);

            await db.SaveChangesAsync(ct);

            commitAttempted = true;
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

            if (!commitAttempted &&
                createdPhotoId is Guid orphanId &&
                photoStorage is not null)
            {
                try
                {
                    await photoStorage.DeleteAsync(
                        orphanId,
                        CancellationToken.None);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(
                        "Registration photo cleanup failed for {PhotoId}. Exception type: {ExceptionType}.",
                        orphanId,
                        exception.GetType().Name);
                }
            }
        }
    }
}
