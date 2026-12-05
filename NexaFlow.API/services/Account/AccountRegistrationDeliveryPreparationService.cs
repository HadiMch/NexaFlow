using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryPreparationService(
    AccountRegistrationDeliveryEligibilityService eligibility,
    AccountRegistrationTokenProtector protector,
    AccountRegistrationTokenService tokens,
    AccountRegistrationEmailMessageFactory messages,
    TimeProvider timeProvider)
{
    public async Task<(
        AccountRegistrationDeliveryPreparationResult Result,
        EmailMessage? Message,
        DateTime? ExpiresAt)> PrepareAsync(
            AccountRegistrationDeliveryClaim claim,
            CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(claim);

        ct.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var candidate = await eligibility
            .EligibleLease(claim, now)
            .Select(item => new
            {
                item.RegistrationId,
                item.ProtectedToken,
                item.Registration.TokenHash,
                item.Registration.Email,
                item.Registration.ExpiresAt
            })
            .SingleOrDefaultAsync(ct);

        if (candidate is null)
        {
            var owned = await eligibility
                .OwnedLease(
                    claim,
                    timeProvider.GetUtcNow().UtcDateTime)
                .AnyAsync(ct);

            return (
                owned
                    ? AccountRegistrationDeliveryPreparationResult
                        .RegistrationIneligible
                    : AccountRegistrationDeliveryPreparationResult
                        .LeaseUnavailable,
                null,
                null);
        }

        if (!protector.TryUnprotect(
                candidate.RegistrationId,
                candidate.ProtectedToken,
                out var token) ||
            !tokens.MatchesToken(token, candidate.TokenHash))
        {
            return (
                AccountRegistrationDeliveryPreparationResult
                    .InvalidProtectedToken,
                null,
                null);
        }

        ct.ThrowIfCancellationRequested();

        try
        {
            var message = messages.Create(
                candidate.Email,
                candidate.RegistrationId,
                token,
                candidate.ExpiresAt);

            return (
                AccountRegistrationDeliveryPreparationResult.Ready,
                message,
                candidate.ExpiresAt);
        }
        catch (ArgumentException)
        {
            return (
                AccountRegistrationDeliveryPreparationResult
                    .InvalidMessage,
                null,
                null);
        }
    }
}
