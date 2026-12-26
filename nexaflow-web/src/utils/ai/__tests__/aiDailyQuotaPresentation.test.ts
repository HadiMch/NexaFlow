import { describe, expect, it } from "vitest";
import { getAiStreamingErrorMessage } from "../getAiStreamingErrorMessage";

describe("AI daily quota presentation", () => {
  it("explains when daily generation becomes available", () => {
    expect(
      getAiStreamingErrorMessage("daily_quota_exceeded"),
    ).toContain("midnight UTC");
  });

  it("distinguishes quotas from provider congestion", () => {
    expect(
      getAiStreamingErrorMessage("daily_quota_exceeded"),
    ).not.toBe(
      getAiStreamingErrorMessage("rate_limited"),
    );
  });
});
