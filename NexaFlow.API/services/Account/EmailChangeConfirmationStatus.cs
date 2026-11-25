namespace NexaFlow.API.Services.Account;

public enum EmailChangeConfirmationStatus
{
    Success,
    InactiveAccount,
    InvalidVerification,
    EmailUnavailable,
    ConcurrentModification,
    UpdateFailed
}