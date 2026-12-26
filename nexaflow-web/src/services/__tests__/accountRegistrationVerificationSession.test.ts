import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

import {
  captureRegistrationVerification,
  clearRegistrationVerification,
  getRegistrationVerification,
  getRegistrationVerificationRevision,
  subscribeToRegistrationVerification,
} from "../accountRegistrationVerificationSession";

const path = "/account/verify-registration";

const first = {
  requestId: "12345678-1234-1234-1234-123456789abc",
  token: "A".repeat(43),
};

const second = {
  requestId: "87654321-4321-4321-4321-cba987654321",
  token: "B".repeat(42) + "A",
};

function navigateTo(verification = first) {
  window.history.replaceState(
    null,
    "",
    `${path}#requestId=${verification.requestId}&token=${btoa(verification.token).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "")}`,
  );
}

describe("registration verification session", () => {
  beforeEach(() => {
    clearRegistrationVerification();
    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    clearRegistrationVerification();
    window.history.replaceState(null, "", "/");
    vi.restoreAllMocks();
  });

  it("captures verification credentials and removes the fragment", () => {
    navigateTo();
    captureRegistrationVerification();

    expect(getRegistrationVerification()).toEqual(first);
    expect(window.location.pathname).toBe(path);
    expect(window.location.hash).toBe("");
    expect(window.location.search).toBe("");
  });

  it("rejects credentials in query parameters", () => {
    window.history.replaceState(
      null,
      "",
      `${path}?requestId=${first.requestId}&token=${first.token}`,
    );

    captureRegistrationVerification();

    expect(getRegistrationVerification()).toBeNull();
    expect(window.location.search).toBe("");
  });

  it("rejects mixed query and fragment credentials", () => {
    window.history.replaceState(
      null,
      "",
      `${path}?unexpected=value#requestId=${first.requestId}&token=${first.token}`,
    );

    captureRegistrationVerification();

    expect(getRegistrationVerification()).toBeNull();
    expect(window.location.search).toBe("");
    expect(window.location.hash).toBe("");
  });

  it("sanitizes malformed verification fragments", () => {
    window.history.replaceState(null, "", `${path}#invalid`);

    captureRegistrationVerification();

    expect(getRegistrationVerification()).toBeNull();
    expect(window.location.hash).toBe("");
  });

  it("ignores credentials on unrelated routes", () => {
    window.history.replaceState(
      null,
      "",
      `/login#requestId=${first.requestId}&token=${first.token}`,
    );

    captureRegistrationVerification();

    expect(getRegistrationVerification()).toBeNull();
  });

  it("does not write credentials to browser storage", () => {
    const storageSpy = vi.spyOn(Storage.prototype, "setItem");

    navigateTo();
    captureRegistrationVerification();

    expect(storageSpy).not.toHaveBeenCalled();
  });

  it("returns a defensive copy of verification credentials", () => {
    navigateTo();
    captureRegistrationVerification();

    const verification = getRegistrationVerification();

    if (!verification) {
      throw new Error("Expected verification credentials");
    }

    verification.token = "modified-token";

    expect(getRegistrationVerification()).toEqual(first);
  });

  it("preserves credentials after the URL has been sanitized", () => {
    navigateTo();

    captureRegistrationVerification();
    captureRegistrationVerification();

    expect(getRegistrationVerification()).toEqual(first);
  });

  it("replaces credentials when a newer link is opened", () => {
    navigateTo();
    captureRegistrationVerification();

    navigateTo(second);
    captureRegistrationVerification();

    expect(getRegistrationVerification()).toEqual(second);
  });

  it("prevents outdated requests from clearing newer credentials", () => {
    navigateTo();
    captureRegistrationVerification();

    navigateTo(second);
    captureRegistrationVerification();

    clearRegistrationVerification(first);

    expect(getRegistrationVerification()).toEqual(second);
  });

  it("clears the matching verification credentials", () => {
    navigateTo();
    captureRegistrationVerification();

    clearRegistrationVerification(first);

    expect(getRegistrationVerification()).toBeNull();
  });

  it("increments the revision after verification changes", () => {
    const revision = getRegistrationVerificationRevision();

    navigateTo();
    captureRegistrationVerification();

    expect(getRegistrationVerificationRevision()).toBe(
      revision + 1,
    );

    clearRegistrationVerification();

    expect(getRegistrationVerificationRevision()).toBe(
      revision + 2,
    );
  });

  it("notifies subscribers when verification changes", () => {
    const listener = vi.fn();
    const unsubscribe = subscribeToRegistrationVerification(listener);

    try {
      navigateTo();
      captureRegistrationVerification();

      expect(listener).toHaveBeenCalledTimes(1);

      clearRegistrationVerification();

      expect(listener).toHaveBeenCalledTimes(2);
    } finally {
      unsubscribe();
    }
  });

  it("does not notify unsubscribed listeners", () => {
    const listener = vi.fn();
    const unsubscribe = subscribeToRegistrationVerification(listener);

    unsubscribe();

    navigateTo();
    captureRegistrationVerification();

    expect(listener).not.toHaveBeenCalled();
  });

  it("clears previous credentials after a malformed replacement", () => {
    navigateTo();
    captureRegistrationVerification();

    window.history.replaceState(null, "", `${path}#invalid`);
    captureRegistrationVerification();

    expect(getRegistrationVerification()).toBeNull();
  });
});
