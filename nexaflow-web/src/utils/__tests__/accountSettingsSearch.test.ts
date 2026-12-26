import { describe, expect, it } from "vitest";
import { accountSettingsSearchResults } from "../accountSettingsSearch";

describe("Account and Security search destinations", () => {
  it.each([
    "password",
    "connected-accounts",
    "mfa",
    "passkeys",
    "sessions",
    "security-activity",
  ])("routes %s to Security", (id) => {
    const result = accountSettingsSearchResults.find(
      (item) => item.id === id,
    );

    expect(result?.path).toBe(`/security?section=${id}`);
  });

  it.each([
    "profile-photo",
    "personal-profile",
    "email-address",
    "deactivation",
  ])("routes %s to My Account", (id) => {
    const result = accountSettingsSearchResults.find(
      (item) => item.id === id,
    );

    expect(result?.path).toBe(`/account?section=${id}`);
  });

  it("contains no duplicate setting identifiers", () => {
    const ids = accountSettingsSearchResults.map((item) => item.id);

    expect(new Set(ids).size).toBe(ids.length);
  });
});
