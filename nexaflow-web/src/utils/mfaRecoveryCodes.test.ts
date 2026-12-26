import { describe, expect, it } from "vitest";
import { validateRecoveryCodes } from "./mfaValidation";

describe("MFA recovery-code response validation", () => {
  const codes = Array.from(
    { length: 10 },
    (_, index) => index.toString(16).padStart(32, "A"),
  );

  it("accepts ten unique recovery codes", () => {
    expect(validateRecoveryCodes(codes)).toEqual(codes);
  });

  it("returns an independent array", () => {
    expect(validateRecoveryCodes(codes)).not.toBe(codes);
  });

  it.each([
    null,
    undefined,
    {},
    "",
    [],
    codes.slice(0, 9),
    [...codes, "F".repeat(32)],
  ])("rejects invalid recovery-code collections", (value) => {
    expect(() => validateRecoveryCodes(value)).toThrow();
  });

  it("rejects duplicate codes", () => {
    expect(() =>
      validateRecoveryCodes(Array(10).fill(codes[0])),
    ).toThrow();
  });

  it("rejects duplicates with different casing", () => {
    const duplicate = [...codes];
    duplicate[1] = duplicate[0].toLowerCase();

    expect(() => validateRecoveryCodes(duplicate)).toThrow();
  });

  it("rejects malformed codes", () => {
    const malformed = [...codes];
    malformed[0] = "invalid";

    expect(() => validateRecoveryCodes(malformed)).toThrow();
  });
});
