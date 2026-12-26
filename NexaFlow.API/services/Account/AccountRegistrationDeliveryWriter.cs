using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryWriter(
    AppDbContext db,
    AccountRegistrationTokenService tokens,
    AccountRegistrationTokenProtector protector,
    TimeProvider timeProvider)
{
    public AccountRegistrationDelivery Enqueue(
        PendingAccountRegistration registration,
        string token)
    {
        ArgumentNullException.ThrowIfNull(registration);

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "An active database transaction is required.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (registration.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(registration.UserId) ||
            string.IsNullOrWhiteSpace(registration.Email) ||
            string.IsNullOrWhiteSpace(registration.NormalizedEmail) ||
            string.IsNullOrWhiteSpace(registration.SecurityStamp) ||
            registration.CreatedAt > now ||
            registration.ExpiresAt <= now ||
            registration.ConsumedAt is not null ||
            registration.CancelledAt is not null)
        {
            throw new InvalidOperationException(
                "Registration is not eligible for delivery.");
        }

        if (!tokens.MatchesToken(token, registration.TokenHash))
        {
            throw new ArgumentException(
                "The token does not match the registration.",
                nameof(token));
        }

        var delivery = new AccountRegistrationDelivery
        {
            RegistrationId = registration.Id,
            ProtectedToken = protector.Protect(
                registration.Id, token),
            Status = AccountRegistrationDeliveryStatus.Pending,
            CreatedAt = now,
            NextAttemptAt = now
        };

        db.AccountRegistrationDeliveries.Add(delivery);

        return delivery;
    }
}
