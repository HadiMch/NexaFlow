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
