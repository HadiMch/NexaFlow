import { describe, expect, it } from "vitest";

import {
  describeSecurityEvent,
} from "../securityEventPresentation";

describe("Security event presentation", () => {
  it.each([
    ["SignInSucceeded", "Successful sign-in", false],
    ["SignInFailed", "Unsuccessful sign-in", true],
    ["SignedOut", "Signed out", false],
    ["SessionRevoked", "Session revoked", false],
    ["OtherSessionsRevoked", "Other sessions revoked", false],
    ["PasswordChanged", "Password changed", false],
    ["PasswordResetCompleted", "Password reset completed", false],
    ["EmailChanged", "Email address changed", false],
    ["PasskeyRegistered", "Passkey added", false],
    ["PasskeyAuthenticationSucceeded", "Passkey sign-in", false],
    ["PasskeyAuthenticationFailed", "Unsuccessful passkey sign-in", true],
    ["PasskeyRenamed", "Passkey renamed", false],
    ["PasskeyRevoked", "Passkey removed", false],
    ["AccountDeactivated", "Account deactivated", true],
    ["ExternalLoginLinked", "External account connected", false],
    ["ExternalLoginUnlinked", "External account disconnected", true],
    ["AccountLocked", "Account temporarily locked", true],
    ["MfaEnabled", "Two-factor authentication enabled", false],
    ["MfaDisabled", "Two-factor authentication disabled", true],
    ["MfaRecoveryCodesRegenerated", "Recovery codes regenerated", false],
  ])(
    "describes %s correctly",
    (type, label, warning) => {
      const result = describeSecurityEvent(type);

      expect(result.label).toBe(label);
      expect(result.warning).toBe(warning);
      expect(result.description.length).toBeGreaterThan(0);
    },
  );

  it.each([
    "unknown",
    "__proto__",
    "constructor",
    "toString",
    "<script>alert(1)</script>",
  ])("uses a safe fallback for %s", (type) => {
    const result = describeSecurityEvent(type);

    expect(result.label).toBe("Security activity");
    expect(result.warning).toBe(false);
  });
});
