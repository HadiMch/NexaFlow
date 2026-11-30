import { beforeEach, describe, expect, it, vi } from "vitest";

const FIRST = "1234567890abcdef1234567890abcdef";
const SECOND = "abcdef1234567890abcdef1234567890";
const STORAGE_KEY = "nexaflow-account-session-v1";

async function loadSelection() {
  return import("../apiSecurity/accountSessionSelection");
}

describe("account session selection", () => {
  beforeEach(() => {
    sessionStorage.clear();
    vi.resetModules();
  });

  it.each([
    null,
    undefined,
    "",
    "invalid",
    FIRST.toUpperCase(),
    "00000000000000000000000000000000",
    "12345678-90ab-cdef-1234-567890abcdef",
    FIRST + "a",
    123,
  ])("rejects invalid identifier %s", async (value) => {
    const selection = await loadSelection();

    expect(selection.isValidAccountSessionId(value)).toBe(false);
  });

  it("accepts a canonical session identifier", async () => {
    const selection = await loadSelection();

    expect(selection.isValidAccountSessionId(FIRST)).toBe(true);
  });

  it("starts without a selected session", async () => {
    const selection = await loadSelection();

    expect(selection.getSelectedAccountSession()).toBeNull();
  });

  it("persists selection in tab storage", async () => {
    const selection = await loadSelection();

    selection.selectAccountSession(FIRST);

    expect(selection.getSelectedAccountSession()).toBe(FIRST);
    expect(sessionStorage.getItem(STORAGE_KEY)).toBe(FIRST);
  });

  it("restores selection after module reload", async () => {
    const selection = await loadSelection();

    selection.selectAccountSession(FIRST);

    vi.resetModules();

    const restored = await loadSelection();

    expect(restored.getSelectedAccountSession()).toBe(FIRST);
  });

  it("replaces the previous selection", async () => {
    const selection = await loadSelection();

    selection.selectAccountSession(FIRST);
    selection.selectAccountSession(SECOND);

    expect(selection.getSelectedAccountSession()).toBe(SECOND);
    expect(sessionStorage.getItem(STORAGE_KEY)).toBe(SECOND);
  });

  it("clears both memory and tab storage", async () => {
    const selection = await loadSelection();

    selection.selectAccountSession(FIRST);
    selection.clearAccountSession();

    expect(selection.getSelectedAccountSession()).toBeNull();
    expect(sessionStorage.getItem(STORAGE_KEY)).toBeNull();
  });

  it("removes malformed persisted identifiers", async () => {
    sessionStorage.setItem(STORAGE_KEY, "invalid");

    const selection = await loadSelection();

    expect(selection.getSelectedAccountSession()).toBeNull();
    expect(sessionStorage.getItem(STORAGE_KEY)).toBeNull();
  });

  it("preserves selection when replacement is invalid", async () => {
    const selection = await loadSelection();

    selection.selectAccountSession(FIRST);

    expect(() => selection.selectAccountSession("invalid")).toThrow();
    expect(selection.getSelectedAccountSession()).toBe(FIRST);
  });

  it("uses the backend session header contract", async () => {
    const selection = await loadSelection();

    expect(selection.ACCOUNT_SESSION_HEADER).toBe("X-Account-Session");
  });
});
