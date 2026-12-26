import { describe, expect, it } from "vitest";
import { getAiStreamingErrorMessage } from "../getAiStreamingErrorMessage";

describe("AI streaming error presentation", () => {
  it.each([
    ["output_limit", "length limit"],
    ["access_revoked", "no longer available"],
    ["timeout", "too long"],
    ["rate_limited", "temporarily busy"],
    ["unknown", "could not be completed"],
  ])("provides a safe message for %s", (code, expected) => {
    expect(getAiStreamingErrorMessage(code))
      .toContain(expected);
  });

  it("does not expose arbitrary provider error details", () => {
    const technicalError = "Internal exception with sensitive details";

    expect(getAiStreamingErrorMessage(technicalError))
      .not.toContain(technicalError);
  });
});
