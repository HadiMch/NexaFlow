import { describe, expect, it } from "vitest";

import {
  isEmailChangeVerificationNavigation,
} from "../emailChangeNavigation";

const PATH = "/account/confirm-email-change";

describe("isEmailChangeVerificationNavigation", () => {
  it("preserves credentials on the verification page", () => {
    expect(
      isEmailChangeVerificationNavigation(PATH, null),
    ).toBe(true);
  });

  it("preserves credentials during verification-specific login", () => {
    expect(
      isEmailChangeVerificationNavigation("/login", {
        from: PATH,
      }),
    ).toBe(true);
  });

  it.each([
    "/",
    "/account",
    "/customers",
    "/inventory",
    "/workspaces",
    "/tasks",
    "/analytics",
    "/ai-assistant",
  ])("rejects unrelated navigation to %s", (pathname) => {
    expect(
      isEmailChangeVerificationNavigation(pathname, {
        from: PATH,
      }),
    ).toBe(false);
  });

  it.each([
    null,
    undefined,
    {},
    "invalid-state",
    { from: "/" },
    { from: "/account" },
    { from: "https://external.example.com" },
    { from: `${PATH}#token=untrusted` },
    { from: `${PATH}?token=untrusted` },
  ])("rejects unrelated or malformed login state", (state) => {
    expect(
      isEmailChangeVerificationNavigation("/login", state),
    ).toBe(false);
  });
});
