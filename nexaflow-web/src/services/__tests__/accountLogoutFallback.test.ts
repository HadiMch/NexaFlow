import { beforeEach, describe, expect, it, vi } from "vitest";

import {
  clearAccountHistory,
  rememberAccountSelection,
  forgetAccountSelection,
  getPreviousAccountSelections,
} from "../accountSelectionHistory";

import {
  getLogoutFallbackSessions,
} from "../accountLogoutFallback";

import {
  rememberedSessionService,
} from "../rememberedSessionService";

vi.mock("../rememberedSessionService", () => ({
  rememberedSessionService: {
    list: vi.fn(),
  },
}));

const A = "11111111111111111111111111111111";
const B = "22222222222222222222222222222222";
const C = "33333333333333333333333333333333";

function account(sessionId: string) {
  return {
    sessionId,
    email: `${sessionId}@example.com`,
    expiresAt: "2099-01-01T00:00:00Z",
  };
}

describe("Account logout fallback", () => {
  beforeEach(() => {
    clearAccountHistory();
    vi.resetAllMocks();
  });

  it("records account selections in most-recent-first order", () => {
    rememberAccountSelection(A);
    rememberAccountSelection(B);
    rememberAccountSelection(C);

    expect(getPreviousAccountSelections(C)).toEqual([B, A]);
  });

  it("updates history when switching back to an account", () => {
    rememberAccountSelection(A);
    rememberAccountSelection(B);
    rememberAccountSelection(A);

    expect(getPreviousAccountSelections(A)).toEqual([B]);
  });

  it("removes the signed-out account", () => {
    rememberAccountSelection(A);
    rememberAccountSelection(B);

    forgetAccountSelection(B);

    expect(getPreviousAccountSelections(B)).toEqual([A]);
  });

  it("returns the previous valid remembered account", async () => {
    rememberAccountSelection(A);
    rememberAccountSelection(B);

    vi.mocked(rememberedSessionService.list)
      .mockResolvedValue([account(A)]);

    expect(await getLogoutFallbackSessions(B)).toEqual([A]);
  });

  it("excludes expired or unavailable sessions", async () => {
    rememberAccountSelection(A);
    rememberAccountSelection(B);
    rememberAccountSelection(C);

    vi.mocked(rememberedSessionService.list)
      .mockResolvedValue([account(A)]);

    expect(await getLogoutFallbackSessions(C)).toEqual([A]);
  });

  it("never restores the signed-out session", async () => {
    rememberAccountSelection(A);
    rememberAccountSelection(B);

    vi.mocked(rememberedSessionService.list)
      .mockResolvedValue([account(A), account(B)]);

    expect(await getLogoutFallbackSessions(B)).toEqual([A]);
  });

  it("returns no fallback when the last account signs out", async () => {
    rememberAccountSelection(A);

    expect(await getLogoutFallbackSessions(A)).toEqual([]);

    expect(rememberedSessionService.list)
      .not.toHaveBeenCalled();
  });

  it("does not automatically select unrelated remembered accounts", async () => {
    rememberAccountSelection(A);
    rememberAccountSelection(B);

    vi.mocked(rememberedSessionService.list)
      .mockResolvedValue([account(C)]);

    expect(await getLogoutFallbackSessions(B)).toEqual([]);
  });

  it("ignores invalid session identifiers", () => {
    rememberAccountSelection("invalid");
    rememberAccountSelection(A);

    expect(getPreviousAccountSelections(A)).toEqual([]);
  });
});
