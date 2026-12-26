import { describe, expect, it } from "vitest";
import { AxiosError, AxiosHeaders } from "axios";

import { getMfaManagementError } from "./mfaManagementErrors";

function createError(status: number) {
  return new AxiosError(
    "Internal request failure",
    undefined,
    undefined,
    undefined,
    {
      status,
      statusText: "",
      headers: {},
      config: {
        headers: new AxiosHeaders(),
      },
      data: {
        message: "Sensitive internal information",
      },
    },
  );
}

describe("MFA management errors", () => {
  it.each([
    [400, "Unable to verify your credentials"],
    [401, "Your session is no longer available"],
    [404, "currently unavailable"],
    [409, "security settings have changed"],
    [429, "Too many attempts"],
    [500, "Unable to complete"],
  ])("handles HTTP %i safely", (status, message) => {
    const result = getMfaManagementError(createError(status));

    expect(result).toContain(message);
    expect(result).not.toContain("Sensitive internal information");
  });

  it("does not expose unexpected exception details", () => {
    expect(
      getMfaManagementError(new Error("Private information")),
    ).not.toContain("Private information");
  });
});
