import { describe, expect, it } from "vitest";
import { AxiosError } from "axios";

import {
  getPasswordResetRequestError,
  getPasswordResetConfirmationError,
} from "../passwordRecoveryErrors";

function createError(status: number) {
  return new AxiosError(
    "Sensitive internal exception",
    "ERR_BAD_RESPONSE",
    undefined,
    undefined,
    {
      status,
      statusText: "Rejected",
      headers: {},
      config: {} as NonNullable<AxiosError["config"]>,
      data: {
        message: "Sensitive backend response",
        token: "PrivateVerificationToken",
        password: "PrivatePassword",
      },
    },
  );
}

describe("Password recovery error messages", () => {
  it.each([400, 401, 403, 409, 429, 500, 503])(
    "does not expose sensitive recovery errors for HTTP %i",
    (status) => {
      const error = createError(status);

      for (const message of [
        getPasswordResetRequestError(error),
        getPasswordResetConfirmationError(error),
      ]) {
        expect(message).not.toBe("");
        expect(message).not.toContain("Sensitive");
        expect(message).not.toContain("PrivateVerificationToken");
        expect(message).not.toContain("PrivatePassword");
      }
    },
  );

  it("provides rate-limit guidance", () => {
    expect(getPasswordResetRequestError(createError(429)))
      .toContain("Too many");

    expect(getPasswordResetConfirmationError(createError(429)))
      .toContain("Too many");
  });

  it("warns about an uncertain confirmation outcome", () => {
    expect(
      getPasswordResetConfirmationError(new Error("Network failure")),
    ).toContain("may already have changed");
  });

  it("provides temporary unavailability guidance", () => {
    expect(getPasswordResetRequestError(createError(503)))
      .toContain("temporarily unavailable");
  });
});
