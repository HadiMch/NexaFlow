import { afterEach, beforeEach, describe, expect, it } from "vitest";

import {
  capturePasswordResetVerification,
  clearPasswordResetVerification,
  getPasswordResetVerification,
} from "../passwordResetVerificationSession";

const path = "/account/reset-password";

const credentials =
  "requestId=27e40bd7-36d1-48b7-9fb4-808bc85d2c01&token=SyntheticToken";

describe("Password reset URL security", () => {
  beforeEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  it.each([
    `?${credentials}`,
    `?unexpected=value#${credentials}`,
    `?${credentials}#${credentials}`,
  ])("rejects and removes query parameters", (suffix) => {
    window.history.replaceState(null, "", path + suffix);

    capturePasswordResetVerification();

    expect(window.location.pathname).toBe(path);
    expect(window.location.search).toBe("");
    expect(window.location.hash).toBe("");
    expect(getPasswordResetVerification()).toBeNull();
  });

  it("clears an earlier verification after unsafe URL navigation", () => {
    window.history.replaceState(null, "", `${path}#${credentials}`);

    capturePasswordResetVerification();

    expect(getPasswordResetVerification()).not.toBeNull();

    window.history.replaceState(null, "", `${path}?${credentials}`);

    capturePasswordResetVerification();

    expect(getPasswordResetVerification()).toBeNull();
    expect(window.location.search).toBe("");
  });
});
