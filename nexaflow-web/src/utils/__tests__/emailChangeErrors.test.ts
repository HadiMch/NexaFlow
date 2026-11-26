import { AxiosError } from "axios";
import { describe, expect, it } from "vitest";

import {
  getEmailChangeRequestError,
  getEmailChangeConfirmationError,
} from "../emailChangeErrors";

function createError(status: number): AxiosError {
  const error = new AxiosError("Sensitive internal error");

  Object.assign(error, {
    response: {
      status,
      data: {
        message: "Sensitive backend information",
        token: "secret-verification-token",
      },
    },
  });

  return error;
}

describe("getEmailChangeRequestError", () => {
  it.each([
    [400, "Check your new email"],
    [401, "Your session has expired"],
    [403, "was not authorized"],
    [409, "email is unavailable"],
    [429, "Too many email change attempts"],
    [503, "Unable to send the verification email"],
    [500, "Check your inbox before retrying"],
  ])("handles HTTP %i safely", (status, expected) => {
    const message = getEmailChangeRequestError(
      createError(status),
    );

    expect(message).toContain(expected);
    expect(message).not.toContain("Sensitive");
    expect(message).not.toContain("secret-verification-token");
  });

  it("handles unexpected errors safely", () => {
    expect(
      getEmailChangeRequestError(new Error("Internal secret")),
    ).toBe("Unable to request an email change. Please try again.");
  });

  it("handles ambiguous network failures", () => {
    expect(
      getEmailChangeRequestError(new AxiosError("Network error")),
    ).toContain("Check your inbox before retrying");
  });
});

describe("getEmailChangeConfirmationError", () => {
  it.each([
    [400, "invalid or has expired"],
    [401, "Please sign in"],
    [403, "was not authorized"],
    [409, "request a new verification link"],
    [429, "Too many verification attempts"],
    [500, "Verify your account before retrying"],
  ])("handles HTTP %i safely", (status, expected) => {
    const message = getEmailChangeConfirmationError(
      createError(status),
    );

    expect(message).toContain(expected);
    expect(message).not.toContain("Sensitive");
    expect(message).not.toContain("secret-verification-token");
  });

  it("handles unexpected errors safely", () => {
    expect(
      getEmailChangeConfirmationError(
        new Error("Internal secret"),
      ),
    ).toBe(
      "Unable to confirm the email change. Please verify before retrying.",
    );
  });

  it("handles ambiguous network failures", () => {
    expect(
      getEmailChangeConfirmationError(
        new AxiosError("Network error"),
      ),
    ).toContain("Verify your account before retrying");
  });
});
