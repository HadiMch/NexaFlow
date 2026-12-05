using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountRegistrationDeliveryTestHelper
{
    public static AccountRegistrationDelivery CreateDelivery(
        PendingAccountRegistration registration)
    {
        var tokens = new AccountRegistrationTokenService(
            new AccountVerificationTokenService());

        var protector = new AccountRegistrationTokenProtector(
            new EphemeralDataProtectionProvider(),
            tokens);

        var token = tokens.GenerateToken();

        registration.TokenHash = tokens.HashToken(token);

        return new AccountRegistrationDelivery
        {
            RegistrationId = registration.Id,
            ProtectedToken = protector.Protect(
                registration.Id, token),
            CreatedAt = registration.CreatedAt,
            NextAttemptAt = registration.CreatedAt
        };
    }

    public static void MarkProcessing(
        AccountRegistrationDelivery delivery)
    {
        delivery.Status =
            AccountRegistrationDeliveryStatus.Processing;

        delivery.AttemptCount = 1;

        delivery.LastAttemptAt =
            delivery.CreatedAt.AddSeconds(1);

        delivery.LeaseId = Guid.NewGuid();

        delivery.LeaseExpiresAt =
            delivery.LastAttemptAt.Value.AddMinutes(3);
    }
}
