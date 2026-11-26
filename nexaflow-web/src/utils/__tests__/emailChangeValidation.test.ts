import { describe, expect, it } from "vitest";

import { validateEmailChange } from "../emailChangeValidation";

const validInput = {
  currentEmail: "current@example.com",
  newEmail: "new@example.com",
  currentPassword: "SyntheticPassword!2026",
};

describe("validateEmailChange", () => {
  it("accepts a valid email change", () => {
    expect(validateEmailChange(validInput).isValid).toBe(true);
  });

  it("trims surrounding email spaces", () => {
    const result = validateEmailChange({
      ...validInput,
      newEmail: "  new@example.com  ",
    });

    expect(result.normalizedEmail).toBe("new@example.com");
    expect(result.isValid).toBe(true);
  });

  it.each([
    "",
    " ",
    "invalid-email",
    "user@",
    "@example.com",
    "user name@example.com",
    "user@@example.com",
    "user@example.com\r\nBcc: another@example.com",
    "user@example.com\n",
    `${"a".repeat(255)}@example.com`,
  ])("rejects invalid email %j", (newEmail) => {
    expect(
      validateEmailChange({
        ...validInput,
        newEmail,
      }).isValid,
    ).toBe(false);
  });

  it.each([
    "current@example.com",
    "CURRENT@EXAMPLE.COM",
    "  Current@example.com  ",
  ])("rejects unchanged email %j", (newEmail) => {
    const result = validateEmailChange({
      ...validInput,
      newEmail,
    });

    expect(result.emailIsDifferent).toBe(false);
    expect(result.isValid).toBe(false);
  });

  it.each(["", " ", "a".repeat(257)])(
    "rejects invalid current password",
    (currentPassword) => {
      expect(
        validateEmailChange({
          ...validInput,
          currentPassword,
        }).isValid,
      ).toBe(false);
    },
  );

  it("accepts passwords containing surrounding spaces", () => {
    expect(
      validateEmailChange({
        ...validInput,
        currentPassword: "  SyntheticPassword  ",
      }).isValid,
    ).toBe(true);
  });
});
