namespace NexaFlow.API.Services.Account;

public enum AccountRegistrationDeliveryPreparationResult
{
    Ready = 0,
    LeaseUnavailable = 1,
    RegistrationIneligible = 2,
    InvalidProtectedToken = 3,
    InvalidMessage = 4
}
