import { beforeEach, describe, expect, it, vi } from "vitest";

const STORAGE_KEY = "nexaflow-account-session-v1";

describe("external authentication session handoff", () => {
  beforeEach(() => {
    vi.resetModules();
    sessionStorage.clear();
    window.history.replaceState(null, "", "/");
  });

  it("selects the externally authenticated session before API initialization", async () => {
    const sessionId = "abcdef0123456789abcdef0123456789";

    window.history.replaceState(
      null,
      "",
      `/dashboard#nexaflow-session=${sessionId}`,
    );

    const selection = await import("../accountSessionSelection");

    expect(selection.getSelectedAccountSession()).toBe(sessionId);
    expect(sessionStorage.getItem(STORAGE_KEY)).toBe(sessionId);
    expect(window.location.hash).toBe("");
  });

  it("does not accept an invalid external session handoff", async () => {
    window.history.replaceState(
      null,
      "",
      "/dashboard#nexaflow-session=invalid",
    );

    const selection = await import("../accountSessionSelection");

    expect(selection.getSelectedAccountSession()).toBeNull();
    expect(sessionStorage.getItem(STORAGE_KEY)).toBeNull();
  });
});