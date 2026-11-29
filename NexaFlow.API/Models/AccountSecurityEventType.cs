namespace NexaFlow.API.Models;

public enum AccountSecurityEventType
{
    SignInSucceeded = 1,
    SignInFailed = 2,
    SignedOut = 3,
    SessionRevoked = 4,
    OtherSessionsRevoked = 5,
    PasswordChanged = 6,
    PasswordResetCompleted = 7,
    EmailChanged = 8,
    AccountLocked = 9
}
