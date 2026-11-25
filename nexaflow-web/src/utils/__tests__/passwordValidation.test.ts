import { describe, expect, it } from "vitest";

import {
  validatePasswordChange,
  MIN_PASSWORD_LENGTH,
  MAX_PASSWORD_LENGTH,
  MIN_UNIQUE_CHARACTERS,
} from "../passwordValidation";

import type { ChangePasswordRequest } from "../../types/account";

const validRequest: ChangePasswordRequest = {
  currentPassword: "CurrentPassword!2026",
  newPassword: "NewSecurePassword!2026",
  confirmNewPassword: "NewSecurePassword!2026",
};

describe("validatePasswordChange", () => {
  it("uses the expected password policy", () => {
    expect(MIN_PASSWORD_LENGTH).toBe(14);
    expect(MAX_PASSWORD_LENGTH).toBe(256);
    expect(MIN_UNIQUE_CHARACTERS).toBe(4);
  });

  it("accepts a valid password change", () => {
    expect(validatePasswordChange(validRequest)).toEqual({
      meetsLengthRequirement: true,
      meetsUniqueCharacterRequirement: true,
      passwordsMatch: true,
      passwordIsDifferent: true,
      isValid: true,
    });
  });

  it.each([13, 14, 256, 257])(
    "enforces password length boundary at %i characters",
    (length) => {
      const password = "Ab1!".repeat(65).slice(0, length);

      const result = validatePasswordChange({
        ...validRequest,
        newPassword: password,
        confirmNewPassword: password,
      });

      const expected = length >= 14 && length <= 256;

      expect(result.meetsLengthRequirement).toBe(expected);
      expect(result.isValid).toBe(expected);
    },
  );

  it.each([
    ["ABCABCABCABCABC", false],
    ["ABCDABCDABCDABCD", true],
  ])(
    "enforces distinct character requirements for %s",
    (password, expected) => {
      const result = validatePasswordChange({
        ...validRequest,
        newPassword: password,
        confirmNewPassword: password,
      });

      expect(result.meetsUniqueCharacterRequirement).toBe(expected);

      expect(result.isValid).toBe(expected);
    },
  );

  it("rejects an empty current password", () => {
    expect(
      validatePasswordChange({
        ...validRequest,
        currentPassword: "",
      }).isValid,
    ).toBe(false);
  });

  it("rejects an oversized current password", () => {
    expect(
      validatePasswordChange({
        ...validRequest,
        currentPassword: "A".repeat(257),
      }).isValid,
    ).toBe(false);
  });

  it("rejects mismatched confirmation", () => {
    const result = validatePasswordChange({
      ...validRequest,
      confirmNewPassword: "DifferentPassword!2026",
    });

    expect(result.passwordsMatch).toBe(false);
    expect(result.isValid).toBe(false);
  });

  it("rejects reuse of the current password", () => {
    const result = validatePasswordChange({
      ...validRequest,
      newPassword: validRequest.currentPassword,
      confirmNewPassword: validRequest.currentPassword,
    });

    expect(result.passwordIsDifferent).toBe(false);
    expect(result.isValid).toBe(false);
  });

  it("does not trim passwords during validation", () => {
    const password = " Abcdefghijkl ";

    expect(password).toHaveLength(14);

    const result = validatePasswordChange({
      ...validRequest,
      newPassword: password,
      confirmNewPassword: password,
    });

    expect(result.isValid).toBe(true);
  });
});
