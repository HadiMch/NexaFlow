namespace NexaFlow.API.Services.Account;

public enum AccountDeactivationStatus
{
    Success = 0,
    InvalidAccount = 1,
    InvalidSession = 2,
    InvalidPassword = 3,
    InvalidSecondFactor = 4,
    VerificationUnavailable = 5,
    OwnsWorkspaces = 6,
    LockedOut = 7,
    ConcurrentModification = 8
}
