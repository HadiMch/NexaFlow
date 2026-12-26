import { describe, expect, it } from "vitest";

import {
  isMfaLoginChallenge,
  normalizeAuthenticatorCode,
  normalizeRecoveryCode,
  normalizeMfaCode,
} from "./mfaValidation";

describe("MFA validation", () => {
  const now = Date.parse("2026-12-07T12:00:00Z");

  const challenge = {
    requiresMfa: true,
    challengeToken: "A".repeat(43),
    expiresAt: "2026-12-07T12:05:00Z",
  };

  it("accepts a valid challenge", () => {
    expect(isMfaLoginChallenge(challenge, now)).toBe(true);
  });

  it.each([
    null,
    undefined,
    "",
    {},
    { ...challenge, requiresMfa: false },
    { ...challenge, challengeToken: "short" },
    { ...challenge, challengeToken: "!".repeat(43) },
    { ...challenge, expiresAt: "invalid" },
    { ...challenge, expiresAt: "2026-12-07T12:00:00Z" },
    { ...challenge, expiresAt: "2026-12-07T11:59:00Z" },
  ])("rejects an invalid challenge", (value) => {
    expect(isMfaLoginChallenge(value, now)).toBe(false);
  });

  it.each(["123456", "000000", "012345"])(
    "accepts six-digit authenticator code %s",
    (code) => {
      expect(normalizeAuthenticatorCode(code)).toBe(code);
    },
  );

  it.each([
    "",
    "12345",
    "1234567",
    "12345a",
    " 123456",
    "123 456",
    "１２３４５６",
  ])("rejects invalid authenticator code %s", (code) => {
    expect(normalizeAuthenticatorCode(code)).toBeNull();
  });

  it("normalizes formatted recovery codes", () => {
    expect(
      normalizeRecoveryCode(
        "abcd-1234-abcd-1234-abcd-1234-abcd-1234",
      ),
    ).toBe("ABCD1234ABCD1234ABCD1234ABCD1234");
  });

  it("normalizes surrounding whitespace", () => {
    expect(
      normalizeRecoveryCode(` ${"a".repeat(32)} `),
    ).toBe("A".repeat(32));
  });

  it.each([
    "",
    "123456",
    "A".repeat(31),
    "A".repeat(33),
    "G".repeat(32),
    "A".repeat(65),
  ])("rejects invalid recovery codes", (code) => {
    expect(normalizeRecoveryCode(code)).toBeNull();
  });

  it("does not confuse authenticator and recovery codes", () => {
    expect(normalizeMfaCode("123456", true)).toBeNull();
    expect(normalizeMfaCode("A".repeat(32), false)).toBeNull();
  });
});
