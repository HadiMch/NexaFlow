namespace NexaFlow.API.Services.Mfa;

public enum AccountMfaOperationStatus
{
    Success,
    Disabled,
    InvalidAccount,
    InvalidSession,
    InvalidPassword,
    AlreadyEnabled,
    EnrollmentUnavailable,
    InvalidCode,
    LockedOut,
    InvalidChallenge,
    NotEnabled,
    VerificationUnavailable
}
