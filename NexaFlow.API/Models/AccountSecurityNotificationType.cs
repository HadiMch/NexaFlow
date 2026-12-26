namespace NexaFlow.API.Models;

public enum AccountSecurityNotificationType
{
    EmailChanged = 1,
    PasswordChanged = 2,
    PasswordReset = 3,
    MfaEnabled = 4,
    MfaDisabled = 5,
    MfaRecoveryCodesRegenerated = 6,
    AlreadyRegistered = 7,
    WorkspaceOwnershipRequested = 8
}
