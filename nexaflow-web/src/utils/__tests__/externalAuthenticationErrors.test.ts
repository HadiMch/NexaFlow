import { describe, expect, it } from "vitest";
import { getExternalAuthenticationError } from "../externalAuthenticationErrors";

describe("external authentication errors", () => {
  it("returns null when no callback result exists", () => {
    expect(getExternalAuthenticationError("")).toBeNull();
  });

  it("handles provider authentication failure", () => {
    expect(
      getExternalAuthenticationError("?externalAuthentication=failed"),
    ).toContain("Google or Microsoft");
  });

  it("handles an unlinked provider identity", () => {
    expect(
      getExternalAuthenticationError("?externalAuthentication=not-linked"),
    ).toContain("isn't connected to NexaFlow");
  });

  it("handles provider login lockout", () => {
    expect(
      getExternalAuthenticationError("?externalAuthentication=locked-out"),
    ).toContain("temporarily locked");
  });

  it("uses a safe fallback for unknown results", () => {
    expect(
      getExternalAuthenticationError("?externalAuthentication=unknown"),
    ).toContain("could not be completed");
  });

  it("preserves normal behavior for unrelated query parameters", () => {
    expect(
      getExternalAuthenticationError("?returnPath=%2Fdashboard"),
    ).toBeNull();
  });
});