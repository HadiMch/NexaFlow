import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  captureEmailChangeVerification,
  clearEmailChangeVerification,
  getEmailChangeVerificationRevision,
  subscribeToEmailChangeVerification,
} from "../emailChangeVerificationSession";

const PATH = "/account/confirm-email-change";

const REQUEST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";

function capture(token = "Synthetic_Verification-Token") {
  window.history.replaceState(
    null,
    "",
    `${PATH}#requestId=${REQUEST_ID}&token=${token}`,
  );

  captureEmailChangeVerification();
}

describe("verification credential subscriptions", () => {
  beforeEach(() => {
    clearEmailChangeVerification();
  });

  afterEach(() => {
    clearEmailChangeVerification();
    window.history.replaceState(null, "", "/");
  });

  it("notifies subscribers when credentials are captured", () => {
    const listener = vi.fn();

    const unsubscribe =
      subscribeToEmailChangeVerification(listener);

    try {
      capture();

      expect(listener).toHaveBeenCalledTimes(1);
    } finally {
      unsubscribe();
    }
  });

  it("notifies subscribers when credentials are cleared", () => {
    capture();

    const listener = vi.fn();

    const unsubscribe =
      subscribeToEmailChangeVerification(listener);

    try {
      clearEmailChangeVerification();

      expect(listener).toHaveBeenCalledTimes(1);
    } finally {
      unsubscribe();
    }
  });

  it("does not notify subscribers for unchanged credentials", () => {
    capture();

    const listener = vi.fn();

    const unsubscribe =
      subscribeToEmailChangeVerification(listener);

    try {
      capture();

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });

  it("does not notify subscribers after unsubscribe", () => {
    const listener = vi.fn();

    const unsubscribe =
      subscribeToEmailChangeVerification(listener);

    unsubscribe();

    capture();

    expect(listener).not.toHaveBeenCalled();
  });

  it("changes the revision when credentials change", () => {
    const initial = getEmailChangeVerificationRevision();

    capture();

    expect(getEmailChangeVerificationRevision())
      .toBe(initial + 1);

    capture("Replacement_Verification-Token");

    expect(getEmailChangeVerificationRevision())
      .toBe(initial + 2);

    clearEmailChangeVerification();

    expect(getEmailChangeVerificationRevision())
      .toBe(initial + 3);
  });

  it("preserves the revision when conditional cleanup does not match", () => {
    capture();

    const initial = getEmailChangeVerificationRevision();

    clearEmailChangeVerification({
      requestId: REQUEST_ID,
      token: "different-token",
    });

    expect(getEmailChangeVerificationRevision())
      .toBe(initial);
  });
});
