import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook, waitFor } from "@testing-library/react";

import useAccountSessions from "../useAccountSessions";

import { accountSessionService } from "../../services/accountSessionService";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

import type { AccountSession } from "../../types/accountSession";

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

describe("useAccountSessions security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    resetSessionExpiration();
  });

  it("aborts pending session loading when unmounted", async () => {
    let signal: AbortSignal | undefined;

    vi.mocked(accountSessionService.list)
      .mockImplementation((value) => {
        signal = value;
        return new Promise(() => {});
      });

    const { unmount } = renderHook(() => useAccountSessions());

    await waitFor(() => {
      expect(signal?.aborted).toBe(false);
    });

    unmount();

    expect(signal?.aborted).toBe(true);
  });

  it("ignores session data from an outdated authentication generation", async () => {
    let resolve!: (sessions: AccountSession[]) => void;

    vi.mocked(accountSessionService.list)
      .mockImplementation(() => new Promise((complete) => {
        resolve = complete;
      }));

    const { result } = renderHook(() => useAccountSessions());

    await waitFor(() => {
      expect(accountSessionService.list).toHaveBeenCalledOnce();
    });

    resetSessionExpiration();

    await act(async () => {
      resolve([otherSession]);
    });

    expect(result.current.sessions).toEqual([]);
    expect(result.current.loaded).toBe(false);
  });

  it("prevents duplicate revocation requests", async () => {
    let resolve!: () => void;

    vi.mocked(accountSessionService.list)
      .mockResolvedValue([currentSession, otherSession]);

    vi.mocked(accountSessionService.revoke)
      .mockImplementation(() => new Promise((complete) => {
        resolve = complete;
      }));

    const { result } = renderHook(() => useAccountSessions());

    await waitFor(() => {
      expect(result.current.loaded).toBe(true);
    });

    act(() => {
      result.current.requestAction({
        type: "single",
        session: otherSession,
      });
    });

    let first!: Promise<void>;
    let second!: Promise<void>;

    act(() => {
      first = result.current.confirmAction();
      second = result.current.confirmAction();
    });

    expect(accountSessionService.revoke).toHaveBeenCalledOnce();

    await act(async () => {
      resolve();
      await Promise.all([first, second]);
    });
  });

  it("ignores a completed mutation after the authentication generation changes", async () => {
    let resolve!: () => void;

    vi.mocked(accountSessionService.list)
      .mockResolvedValue([currentSession, otherSession]);

    vi.mocked(accountSessionService.revoke)
      .mockImplementation(() => new Promise((complete) => {
        resolve = complete;
      }));

    const { result } = renderHook(() => useAccountSessions());

    await waitFor(() => {
      expect(result.current.loaded).toBe(true);
    });

    act(() => {
      result.current.requestAction({
        type: "single",
        session: otherSession,
      });
    });

    let pending!: Promise<void>;

    act(() => {
      pending = result.current.confirmAction();
    });

    resetSessionExpiration();

    await act(async () => {
      resolve();
      await pending;
    });

    expect(result.current.success).toBe("");
    expect(accountSessionService.list).toHaveBeenCalledTimes(1);
  });
});
