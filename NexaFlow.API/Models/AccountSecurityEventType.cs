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
    AccountLocked = 9,
    MfaEnabled = 10,
    MfaDisabled = 11,
    MfaRecoveryCodesRegenerated = 12,
    PasskeyRegistered = 13,
    PasskeyAuthenticationSucceeded = 14,
    PasskeyAuthenticationFailed = 15,
    PasskeyRenamed = 16,
    PasskeyRevoked = 17,
    AccountDeactivated = 18,
    ExternalLoginLinked = 19,
    ExternalLoginUnlinked = 20
}