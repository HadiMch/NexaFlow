namespace NexaFlow.API.Services.Account;

public enum AccountRegistrationConfirmationStatus
{
    Success = 0,
    InvalidVerification = 1,
    ConcurrentModification = 2,
    Unavailable = 3,
    UpdateFailed = 4
}
