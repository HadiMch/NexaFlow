import { describe, expect, it } from "vitest";
import { validateMfaEnrollment } from "./mfaValidation";

describe("MFA enrollment validation", () => {
  const now = Date.parse("2026-12-07T12:00:00Z");
  const key = "A".repeat(32);

  const enrollment = {
    key,
    enrollmentUri:
      `otpauth://totp/NexaFlow:test?secret=${key}` +
      "&issuer=NexaFlow&algorithm=SHA1&digits=6&period=30",
    expiresAt: "2026-12-07T12:10:00Z",
  };

  it("accepts valid authenticator configuration", () => {
    expect(validateMfaEnrollment(enrollment, now))
      .toEqual(enrollment);
  });

  it.each([
    null,
    undefined,
    {},
    "",
    { ...enrollment, key: "invalid" },
    { ...enrollment, expiresAt: "invalid" },
    { ...enrollment, expiresAt: "2026-12-07T12:00:00Z" },
    { ...enrollment, enrollmentUri: "https://example.com" },
    {
      ...enrollment,
      enrollmentUri: enrollment.enrollmentUri.replace(
        `secret=${key}`, "secret=INVALID",
      ),
    },
    {
      ...enrollment,
      enrollmentUri: enrollment.enrollmentUri.replace(
        "issuer=NexaFlow", "issuer=Other",
      ),
    },
    {
      ...enrollment,
      enrollmentUri: enrollment.enrollmentUri.replace(
        "digits=6", "digits=8",
      ),
    },
    {
      ...enrollment,
      enrollmentUri: enrollment.enrollmentUri.replace(
        "period=30", "period=60",
      ),
    },
    {
      ...enrollment,
      enrollmentUri: enrollment.enrollmentUri.replace(
        "algorithm=SHA1", "algorithm=SHA256",
      ),
    },
  ])("rejects invalid enrollment responses", (value) => {
    expect(() => validateMfaEnrollment(value, now)).toThrow();
  });
});
