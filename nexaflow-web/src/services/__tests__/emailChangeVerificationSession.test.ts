import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  captureEmailChangeVerification,
  getEmailChangeVerification,
  clearEmailChangeVerification,
} from "../emailChangeVerificationSession";

const PATH = "/account/confirm-email-change";
const REQUEST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const TOKEN = "Synthetic_Base64Url-Token123";

const FRAGMENT = `#requestId=${REQUEST_ID}&token=${TOKEN}`;

describe("emailChangeVerificationSession", () => {
  beforeEach(() => {
    clearEmailChangeVerification();
    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    clearEmailChangeVerification();
    window.history.replaceState(null, "", "/");

    vi.restoreAllMocks();
  });

  it("captures valid verification credentials in memory", () => {
    window.history.replaceState(null, "", PATH + FRAGMENT);

    captureEmailChangeVerification();

    expect(getEmailChangeVerification()).toEqual({
      requestId: REQUEST_ID,
      token: TOKEN,
    });
  });

  it("removes credentials from the browser URL", () => {
    window.history.replaceState(null, "", PATH + FRAGMENT);

    captureEmailChangeVerification();

    expect(window.location.pathname).toBe(PATH);
    expect(window.location.hash).toBe("");
    expect(window.location.href).not.toContain(TOKEN);
  });

  it("does not persist credentials in browser storage", () => {
    window.history.replaceState(null, "", PATH + FRAGMENT);

    const storage = vi.spyOn(Storage.prototype, "setItem");

    captureEmailChangeVerification();

    expect(storage).not.toHaveBeenCalled();
  });

  it("does not capture verification credentials on unrelated routes", () => {
    window.history.replaceState(null, "", "/account" + FRAGMENT);

    captureEmailChangeVerification();

    expect(getEmailChangeVerification()).toBeNull();
  });

  it("removes malformed fragments without retaining credentials", () => {
    window.history.replaceState(
      null,
      "",
      PATH + "#requestId=invalid&token=invalid",
    );

    captureEmailChangeVerification();

    expect(getEmailChangeVerification()).toBeNull();
    expect(window.location.hash).toBe("");
  });

  it("preserves captured credentials during repeated initialization", () => {
    window.history.replaceState(null, "", PATH + FRAGMENT);

    captureEmailChangeVerification();
    captureEmailChangeVerification();

    expect(getEmailChangeVerification()).toEqual({
      requestId: REQUEST_ID,
      token: TOKEN,
    });
  });

  it("clears credentials explicitly", () => {
    window.history.replaceState(null, "", PATH + FRAGMENT);

    captureEmailChangeVerification();
    clearEmailChangeVerification();

    expect(getEmailChangeVerification()).toBeNull();
  });

  it("returns a defensive copy of captured credentials", () => {
    window.history.replaceState(null, "", PATH + FRAGMENT);

    captureEmailChangeVerification();

    const credentials = getEmailChangeVerification();

    expect(credentials).not.toBeNull();

    if (credentials) {
      credentials.token = "modified";
    }

    expect(getEmailChangeVerification()?.token).toBe(TOKEN);
  });
});

describe("conditional verification cleanup", () => {
  beforeEach(() => {
    clearEmailChangeVerification();

    window.history.replaceState(
      null,
      "",
      PATH + FRAGMENT,
    );

    captureEmailChangeVerification();
  });

  afterEach(() => {
    clearEmailChangeVerification();

    window.history.replaceState(null, "", "/");
  });

  it("clears matching credentials", () => {
    clearEmailChangeVerification({
      requestId: REQUEST_ID,
      token: TOKEN,
    });

    expect(getEmailChangeVerification()).toBeNull();
  });

  it("preserves credentials with a different request ID", () => {
    clearEmailChangeVerification({
      requestId: "47e40bd7-36d1-48b7-9fb4-808bc85d2c01",
      token: TOKEN,
    });

    expect(getEmailChangeVerification()?.requestId)
      .toBe(REQUEST_ID);
  });

  it("preserves credentials with a different token", () => {
    clearEmailChangeVerification({
      requestId: REQUEST_ID,
      token: "different-token",
    });

    expect(getEmailChangeVerification()?.token)
      .toBe(TOKEN);
  });

  it("does not remove newer captured credentials", () => {
    const previous = getEmailChangeVerification();

    const replacementToken = "New_Synthetic-Token123";

    window.history.replaceState(
      null,
      "",
      `${PATH}#requestId=${REQUEST_ID}&token=${replacementToken}`,
    );

    captureEmailChangeVerification();

    if (!previous) {
      throw new Error("Expected previous credentials.");
    }

    clearEmailChangeVerification(previous);

    expect(getEmailChangeVerification()?.token)
      .toBe(replacementToken);
  });
});
