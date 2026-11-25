namespace NexaFlow.API.Services.Account;

public enum EmailChangeRequestStatus
{
    Success,
    InactiveAccount,
    InvalidEmail,
    EmailUnchanged,
    PasswordVerificationFailed,
    AccountLocked,
    EmailUnavailable,
    ConcurrentModification,
    DeliveryFailed
}