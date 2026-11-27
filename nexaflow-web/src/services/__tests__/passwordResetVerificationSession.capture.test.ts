import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  capturePasswordResetVerification,
  clearPasswordResetVerification,
  getPasswordResetVerification,


} from "../passwordResetVerificationSession";

const first = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "FirstSyntheticToken",
};


function capture(verification = first) {
  window.history.replaceState(
    null,
    "",
    `/account/reset-password#requestId=${verification.requestId}&token=${verification.token}`,
  );

  capturePasswordResetVerification();
}

describe("Password reset verification capture", () => {
  beforeEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
    vi.restoreAllMocks();
  });

  it("captures and immediately removes URL credentials", () => {
    capture();

    expect(getPasswordResetVerification()).toEqual(first);
    expect(window.location.hash).toBe("");
    expect(window.location.search).toBe("");
    expect(window.location.pathname).toBe("/account/reset-password");
  });

  it("never writes credentials to browser storage", () => {
    const storage = vi.spyOn(Storage.prototype, "setItem");

    capture();

    expect(storage).not.toHaveBeenCalled();
  });

  it("ignores credentials on unrelated routes", () => {
    window.history.replaceState(
      null,
      "",
      `/login#requestId=${first.requestId}&token=${first.token}`,
    );

    capturePasswordResetVerification();

    expect(getPasswordResetVerification()).toBeNull();
  });

  it("ignores query-string verification credentials", () => {
    window.history.replaceState(
      null,
      "",
      `/account/reset-password?requestId=${first.requestId}&token=${first.token}`,
    );

    capturePasswordResetVerification();

    expect(getPasswordResetVerification()).toBeNull();
  });

  it("removes malformed verification fragments", () => {
    capture();

    window.history.replaceState(
      null,
      "",
      "/account/reset-password#invalid",
    );

    capturePasswordResetVerification();

    expect(window.location.hash).toBe("");
    expect(getPasswordResetVerification()).toBeNull();
  });
});
