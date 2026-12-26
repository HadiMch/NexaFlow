import { describe, expect, it } from "vitest";
import { AxiosError } from "axios";

import { getMfaLoginError } from "./mfaLoginErrors";

function createError(status: number) {
  return new AxiosError(
    "Request failed",
    undefined,
    undefined,
    undefined,
    {
      status,
      statusText: "",
      headers: {},
      config: {
        headers: new AxiosError().config?.headers,
      },
      data: {},
    } as NonNullable<AxiosError["response"]>,
  );
}

describe("MFA login errors", () => {
  it("returns a verification-specific error for HTTP 401", () => {
    expect(getMfaLoginError(createError(401)).message)
      .toContain("Unable to verify the code");
  });

  it("handles HTTP 429 without exposing credentials", () => {
    expect(getMfaLoginError(createError(429)).message)
      .toContain("Too many unsuccessful");
  });

  it("handles server errors", () => {
    expect(getMfaLoginError(createError(500)).message)
      .toContain("temporarily unavailable");
  });

  it("does not expose unexpected exception details", () => {
    const result = getMfaLoginError(
      new Error("Sensitive internal information"),
    );

    expect(result.message)
      .not.toContain("Sensitive internal information");
  });
});
