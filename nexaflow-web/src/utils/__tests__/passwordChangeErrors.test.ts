import { describe, expect, it } from "vitest";

import { AxiosError, AxiosHeaders } from "axios";

import { getPasswordChangeError } from "../passwordChangeErrors";

function createHttpError(status: number) {
  return new AxiosError(
    "Internal backend information",
    "ERR_BAD_RESPONSE",
    undefined,
    undefined,
    {
      data: {
        message: "Sensitive internal information",
      },
      status,
      statusText: "Rejected",
      headers: {},
      config: {
        headers: new AxiosHeaders(),
      },
    },
  );
}

describe("getPasswordChangeError", () => {
  it.each([
    [400, "Check your current password"],
    [401, "Your session has expired"],
    [403, "The password change was not authorized"],
    [409, "Your account was modified"],
    [429, "Too many password change attempts"],
    [500, "Unable to confirm the password change"],
    [502, "Unable to confirm the password change"],
  ])("returns a controlled message for HTTP %i", (status, expected) => {
    const message = getPasswordChangeError(createHttpError(status));

    expect(message).toContain(expected);
  });

  it("handles Axios network failures", () => {
    const error = new AxiosError("Network unavailable", "ERR_NETWORK");

    expect(getPasswordChangeError(error)).toContain(
      "your password may already have changed",
    );
  });

  it("handles unexpected errors", () => {
    expect(getPasswordChangeError(new Error("Unexpected failure"))).toBe(
      "Unable to confirm the password change. " +
        "Please verify before retrying.",
    );
  });

  it("does not expose sensitive backend error details", () => {
    const message = getPasswordChangeError(createHttpError(500));

    expect(message).not.toContain("Sensitive internal information");

    expect(message).not.toContain("Internal backend information");
  });
});
