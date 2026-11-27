namespace NexaFlow.API.Services.Account;

public enum PasswordResetConfirmationStatus
{
    Success = 0,
    InvalidVerification = 1,
    InvalidPassword = 2,
    PasswordUnchanged = 3,
    ConcurrentModification = 4,
    UpdateFailed = 5
}
