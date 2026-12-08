import { describe, expect, it } from "vitest";
import { getMfaLoginError } from "./mfaLoginErrors";

describe("MFA login lockout errors", () => {
  it("extracts the server-provided lockout duration", () => {
    const result = getMfaLoginError({
      isAxiosError: true,
      response: {
        status: 429,
        data: {
          code: "account_locked",
          retryAfterSeconds: 125,
        },
      },
    });

    expect(result.lockoutSeconds).toBe(125);
    expect(result.message).toContain("temporarily locked");
  });

  it("uses a safe fallback for missing lockout duration", () => {
    const result = getMfaLoginError({
      isAxiosError: true,
      response: {
        status: 429,
        data: { code: "account_locked" },
      },
    });

    expect(result.lockoutSeconds).toBe(900);
  });

  it("explains incorrect or expired verification codes", () => {
    const result = getMfaLoginError({
      isAxiosError: true,
      response: { status: 401, data: {} },
    });

    expect(result.message).toContain("incorrect or expired");
    expect(result.lockoutSeconds).toBeUndefined();
  });
});
