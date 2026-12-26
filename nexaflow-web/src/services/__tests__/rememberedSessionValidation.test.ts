import { describe, expect, it } from "vitest";
import { validateRememberedSessions } from "../rememberedSessionValidation";

const account = {
  sessionId: "1234567890abcdef1234567890abcdef",
  email: "account@example.com",
  expiresAt: "2030-01-01T00:00:00Z",
};

describe("remembered session validation", () => {
  it("accepts a valid remembered account", () => {
    expect(validateRememberedSessions([account])).toEqual([account]);
  });

  it("accepts an empty response", () => {
    expect(validateRememberedSessions([])).toEqual([]);
  });

  it.each([null, undefined, {}, "invalid", 123])(
    "rejects an invalid response: %s",
    (value) => {
      expect(() => validateRememberedSessions(value)).toThrow();
    },
  );

  it.each([
    { ...account, sessionId: "invalid" },
    { ...account, email: "" },
    { ...account, expiresAt: "invalid" },
    { ...account, email: null },
    null,
  ])("rejects malformed account entries", (value) => {
    expect(() => validateRememberedSessions([value])).toThrow();
  });

  it("rejects duplicate session identifiers", () => {
    expect(() =>
      validateRememberedSessions([account, account]),
    ).toThrow();
  });

  it("rejects responses exceeding browser session capacity", () => {
    expect(() =>
      validateRememberedSessions(Array(6).fill(account)),
    ).toThrow();
  });
});
