import { describe, expect, it } from "vitest";

import { validatePasswordReset } from "../passwordResetValidation";

function validate(password: string, confirmation = password) {
  return validatePasswordReset({
    newPassword: password,
    confirmNewPassword: confirmation,
  });
}

describe("Password reset validation", () => {
  it("accepts a valid matching password", () => {
    expect(validate("SecurePassword!2026").isValid).toBe(true);
  });

  it("rejects empty passwords", () => {
    expect(validate("").isValid).toBe(false);
  });

  it("rejects passwords shorter than fourteen characters", () => {
    expect(validate("Abcd123456789").isValid).toBe(false);
  });

  it("accepts the minimum password length", () => {
    expect(validate("Abcd1234567890").isValid).toBe(true);
  });

  it("accepts the maximum password length", () => {
    expect(validate("abcd".repeat(64)).isValid).toBe(true);
  });

  it("rejects oversized passwords", () => {
    expect(validate("abcd".repeat(64) + "x").isValid).toBe(false);
  });

  it("rejects insufficient distinct characters", () => {
    expect(validate("abc".repeat(5)).isValid).toBe(false);
  });

  it("accepts four distinct characters", () => {
    expect(validate("abcd".repeat(4)).isValid).toBe(true);
  });

  it("rejects mismatched confirmation", () => {
    expect(
      validate("SecurePassword!2026", "DifferentPassword!2026").isValid,
    ).toBe(false);
  });

  it("preserves password whitespace", () => {
    expect(
      validate("  SecurePassword!2026  ").isValid,
    ).toBe(true);

    expect(
      validate("  SecurePassword!2026  ", "SecurePassword!2026").isValid,
    ).toBe(false);
  });
});
