import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook, waitFor } from "@testing-library/react";

import useAccountSessions from "../useAccountSessions";

import {
  accountSessionService,
} from "../../services/accountSessionService";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

import {
  currentSession,
  otherSession,
} from "../../components/account/__tests__/accountSessionTestUtils";

vi.mock("../../services/accountSessionService", () => ({
  accountSessionService: {
    list: vi.fn(),
    revoke: vi.fn(),
    revokeOthers: vi.fn(),
  },
}));

describe("useAccountSessions confirmation security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    resetSessionExpiration();

    vi.mocked(accountSessionService.list)
      .mockResolvedValue([currentSession, otherSession]);
  });

  it.each(["single", "others"] as const)(
    "rejects stale %s revocation confirmation",
    async (type) => {
      const { result } = renderHook(() => useAccountSessions());

      await waitFor(() => {
        expect(result.current.loaded).toBe(true);
      });

      act(() => {
        result.current.requestAction(
          type === "single"
            ? { type, session: otherSession }
            : { type },
        );
      });

      expect(result.current.action).not.toBeNull();

      resetSessionExpiration();

      await act(async () => {
        await result.current.confirmAction();
      });

      expect(accountSessionService.revoke)
        .not.toHaveBeenCalled();

      expect(accountSessionService.revokeOthers)
        .not.toHaveBeenCalled();

      expect(result.current.action).toBeNull();
      expect(result.current.success).toBe("");
    },
  );

  it.each(["single", "others"] as const)(
    "rejects %s action selection from an outdated session list",
    async (type) => {
      const { result } = renderHook(() => useAccountSessions());

      await waitFor(() => {
        expect(result.current.loaded).toBe(true);
      });

      resetSessionExpiration();

      act(() => {
        result.current.requestAction(
          type === "single"
            ? { type, session: otherSession }
            : { type },
        );
      });

      expect(result.current.action).toBeNull();

      expect(accountSessionService.revoke)
        .not.toHaveBeenCalled();

      expect(accountSessionService.revokeOthers)
        .not.toHaveBeenCalled();
    },
  );

  it("does not initiate loading after immediate unmount", async () => {
    const { unmount } = renderHook(() => useAccountSessions());

    unmount();

    await act(async () => {
      await Promise.resolve();
    });

    expect(accountSessionService.list)
      .not.toHaveBeenCalled();
  });
});
