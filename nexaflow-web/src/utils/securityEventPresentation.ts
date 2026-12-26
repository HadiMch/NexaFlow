export interface SecurityEventPresentation {
  label: string;
  description: string;
  warning: boolean;
}

const presentations: Record<string, SecurityEventPresentation> = {
  SignInSucceeded: {
    label: "Successful sign-in",
    description: "A new authentication session was created.",
    warning: false,
  },
  SignInFailed: {
    label: "Unsuccessful sign-in",
    description: "A sign-in attempt was rejected.",
    warning: true,
  },
  SignedOut: {
    label: "Signed out",
    description: "An authentication session was signed out.",
    warning: false,
  },
  SessionRevoked: {
    label: "Session revoked",
    description: "An authentication session was manually revoked.",
    warning: false,
  },
  OtherSessionsRevoked: {
    label: "Other sessions revoked",
    description: "Other authentication sessions were signed out.",
    warning: false,
  },
  PasswordChanged: {
    label: "Password changed",
    description: "Your account password was changed.",
    warning: false,
  },
  PasswordResetCompleted: {
    label: "Password reset completed",
    description: "Your password was reset through account recovery.",
    warning: false,
  },
  EmailChanged: {
    label: "Email address changed",
    description: "Your account email address was updated.",
    warning: false,
  },
  MfaEnabled: {
    label: "Two-factor authentication enabled",
    description: "An authenticator was configured and previous sessions were revoked.",
    warning: false,
  },
  MfaDisabled: {
    label: "Two-factor authentication disabled",
    description: "Authenticator protection was removed and previous sessions were revoked.",
    warning: true,
  },
  MfaRecoveryCodesRegenerated: {
    label: "Recovery codes regenerated",
    description: "Previous recovery codes and authentication sessions were invalidated.",
    warning: false,
  },

  PasskeyRegistered: {
    label: "Passkey added",
    description: "A new passkey was registered for your account.",
    warning: false,
  },
  PasskeyAuthenticationSucceeded: {
    label: "Passkey sign-in",
    description: "Your account was signed in using a passkey.",
    warning: false,
  },
  PasskeyAuthenticationFailed: {
    label: "Unsuccessful passkey sign-in",
    description: "A passkey authentication attempt was rejected.",
    warning: true,
  },
  PasskeyRenamed: {
    label: "Passkey renamed",
    description: "A saved passkey's name was changed.",
    warning: false,
  },
  PasskeyRevoked: {
    label: "Passkey removed",
    description: "A saved passkey was revoked and can no longer sign in.",
    warning: false,
  },
  AccountDeactivated: {
    label: "Account deactivated",
    description: "Your account was deactivated and sign-in is restricted.",
    warning: true,
  },
  ExternalLoginLinked: {
    label: "External account connected",
    description: "A Google or Microsoft account was connected to your NexaFlow account.",
    warning: false,
  },
  ExternalLoginUnlinked: {
    label: "External account disconnected",
    description: "An external sign-in method was disconnected from your account.",
    warning: true,
  },
  AccountLocked: {
    label: "Account temporarily locked",
    description: "Sign-in was temporarily restricted.",
    warning: true,
  },
};

export function describeSecurityEvent(
  type: string,
): SecurityEventPresentation {
  return Object.hasOwn(presentations, type)
    ? presentations[type]
    : {
        label: "Security activity",
        description: "An account security event was recorded.",
        warning: false,
      };
}
