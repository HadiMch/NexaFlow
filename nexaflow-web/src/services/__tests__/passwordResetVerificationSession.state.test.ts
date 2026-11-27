import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  capturePasswordResetVerification,
  clearPasswordResetVerification,
  getPasswordResetVerification,
  getPasswordResetVerificationRevision,
  subscribeToPasswordResetVerification,
} from "../passwordResetVerificationSession";

const first = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "FirstSyntheticToken",
};

const second = {
  requestId: "37e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "SecondSyntheticToken",
};

function capture(verification = first) {
  window.history.replaceState(
    null,
    "",
    `/account/reset-password#requestId=${verification.requestId}&token=${verification.token}`,
  );

  capturePasswordResetVerification();
}

describe("Password reset verification state", () => {
  beforeEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
    vi.restoreAllMocks();
  });

  it("returns a defensive copy of the captured credentials", () => {
    capture();

    const verification = getPasswordResetVerification();

    expect(verification).not.toBeNull();

    if (verification) {
      verification.token = "ModifiedToken";
    }

    expect(getPasswordResetVerification()).toEqual(first);
  });

  it("does not allow an older operation to clear newer credentials", () => {
    capture(first);
    capture(second);

    clearPasswordResetVerification(first);

    expect(getPasswordResetVerification()).toEqual(second);
  });

  it("clears matching verification credentials", () => {
    capture(first);

    clearPasswordResetVerification(first);

    expect(getPasswordResetVerification()).toBeNull();
  });

  it("notifies subscribers about verification changes", () => {
    const listener = vi.fn();
    const unsubscribe = subscribeToPasswordResetVerification(listener);

    const originalRevision = getPasswordResetVerificationRevision();

    try {
      capture();

      expect(listener).toHaveBeenCalledOnce();

      expect(getPasswordResetVerificationRevision()).toBe(
        originalRevision + 1,
      );

      clearPasswordResetVerification();

      expect(listener).toHaveBeenCalledTimes(2);
    } finally {
      unsubscribe();
    }

    capture();

    expect(listener).toHaveBeenCalledTimes(2);
  });

  it("does not discard credentials when capturing a clean URL again", () => {
    capture();

    capturePasswordResetVerification();

    expect(getPasswordResetVerification()).toEqual(first);
  });
});
