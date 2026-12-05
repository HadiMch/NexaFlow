using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public static class AccountRegistrationDeliveryEligibilityQuery
{
    public static IQueryable<AccountRegistrationDelivery>
        WhereRegistrationEligible(
            this IQueryable<AccountRegistrationDelivery> query,
            DateTime now)
    {
        return query.Where(item =>
            item.ProtectedToken != null &&
            item.Registration.ConsumedAt == null &&
            item.Registration.CancelledAt == null &&
            item.Registration.CreatedAt <= now &&
            item.Registration.ExpiresAt > now &&
            item.Registration.User.IsActive &&
            !item.Registration.User.EmailConfirmed &&
            item.Registration.User.Email ==
                item.Registration.Email &&
            item.Registration.User.NormalizedEmail ==
                item.Registration.NormalizedEmail &&
            item.Registration.User.SecurityStamp ==
                item.Registration.SecurityStamp &&
            item.Registration.User.PasswordHash != null &&
            item.Registration.User.PasswordHash != "");
    }
}
