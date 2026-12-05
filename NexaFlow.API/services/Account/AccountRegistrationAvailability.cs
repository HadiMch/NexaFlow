using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationAvailability(
    IOptions<AccountRegistrationOptions> registrationOptions,
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions)
{
    public bool IsAvailable =>
        registrationOptions.Value.Enabled &&
        deliveryOptions.Value.Enabled;
}
