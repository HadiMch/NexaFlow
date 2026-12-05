import { AxiosError, AxiosHeaders } from "axios";
import { describe, expect, it } from "vitest";

import {
  getAccountRegistrationError,
} from "../accountRegistrationErrors";

function createError(status: number) {
  const config = {
    headers: new AxiosHeaders(),
  };

  return new AxiosError(
    "Synthetic request failure",
    "ERR_BAD_RESPONSE",
    config,
    undefined,
    {
      status,
      statusText: "Rejected",
      data: {
        message: "private-server-details",
      },
      headers: {},
      config,
    },
  );
}

describe("registration error handling", () => {
  it("handles invalid registration details", () => {
    expect(
      getAccountRegistrationError(createError(400), "register"),
    ).toBe("Check your registration details and try again.");
  });

  it("handles invalid confirmation credentials", () => {
    expect(
      getAccountRegistrationError(createError(400), "confirm"),
    ).toBe("The verification link or password is invalid or expired.");
  });

  it.each([401, 403, 409])(
    "handles HTTP %i safely",
    (status) => {
      expect(
        getAccountRegistrationError(createError(status), "confirm"),
      ).toBe("Unable to complete the request. Please try again.");
    },
  );

  it.each(["register", "confirm", "resend"] as const)(
    "handles rate limiting for %s",
    (operation) => {
      expect(
        getAccountRegistrationError(createError(429), operation),
      ).toBe("Too many requests. Please wait before trying again.");
    },
  );

  it.each(["register", "confirm", "resend"] as const)(
    "handles disabled registration for %s",
    (operation) => {
      expect(
        getAccountRegistrationError(createError(503), operation),
      ).toBe("Account registration is currently unavailable.");
    },
  );

  it.each([400, 401, 403, 409, 429, 500, 503])(
    "never exposes server details after HTTP %i",
    (status) => {
      expect(
        getAccountRegistrationError(createError(status), "register"),
      ).not.toContain("private-server-details");
    },
  );

  it.each(["register", "confirm", "resend"] as const)(
    "handles unexpected failures for %s",
    (operation) => {
      expect(
        getAccountRegistrationError(
          new Error("private-server-details"),
          operation,
        ),
      ).not.toContain("private-server-details");
    },
  );
});
