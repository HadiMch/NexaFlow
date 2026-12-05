namespace NexaFlow.API.Services.Account;

public enum AccountRegistrationDeliveryProcessingResult
{
    NoDelivery = 0,
    Delivered = 1,
    LeaseLost = 2,
    RegistrationIneligible = 3,
    InvalidProtectedToken = 4,
    InvalidMessage = 5,
    DeliveryFailed = 6
}
