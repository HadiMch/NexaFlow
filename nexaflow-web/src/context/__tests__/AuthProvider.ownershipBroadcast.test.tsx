import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAuth } from "../AuthContext";
import { authService } from "../../services/authService";
import { clearWorkspace } from "../../services/workspaceSelection";

import { subscribeToOwnershipChanges } from
  "../../services/workspaceOwnershipBroadcast";

import { makeUser, wrapper } from "./ownershipRefreshTestUtils";

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

vi.mock("../../services/sessionBroadcast", () => ({
  broadcastSessionEnd: vi.fn(),
  subscribeToSessionBroadcast: vi.fn(() => () => {}),
}));

vi.mock("../../services/workspaceOwnershipBroadcast", () => ({
  subscribeToOwnershipChanges: vi.fn(),
}));

describe("cross-tab ownership permission refresh", () => {
  let notify: () => void;

  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspace();

    vi.mocked(subscribeToOwnershipChanges)
      .mockImplementation((listener) => {
        notify = listener;
        return () => {};
      });
  });

  it.each([
    ["Owner", "Admin"],
    ["Member", "Owner"],
    ["Member", "Member"],
  ])("refreshes the current account from %s to %s",
    async (before, after) => {
      vi.mocked(authService.getCurrentUser)
        .mockResolvedValueOnce(makeUser(before))
        .mockResolvedValue(makeUser(after));

      const { result } = renderHook(() => useAuth(), { wrapper });

      await waitFor(() =>
        expect(result.current.status).toBe("authenticated"),
      );

      act(() => {
        notify();
        notify();
      });

      await waitFor(() =>
        expect(result.current.user?.workspaces[0].role)
          .toBe(after),
      );

      await waitFor(() =>
        expect(authService.getCurrentUser).toHaveBeenCalledTimes(3),
      );
      expect(result.current.status).toBe("authenticated");
      expect(result.current.user?.id).toBe("ownership-user");
    },
  );

  it("refreshes again when ownership changes during an active refresh", async () => {
    let resolveFirst!: (user: ReturnType<typeof makeUser>) => void;

    const firstRefresh = new Promise<ReturnType<typeof makeUser>>(
      (resolve) => {
        resolveFirst = resolve;
      },
    );

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Owner"))
      .mockReturnValueOnce(firstRefresh)
      .mockResolvedValueOnce(makeUser("Member"));

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() =>
      expect(result.current.status).toBe("authenticated"),
    );

    act(() => notify());

    await waitFor(() =>
      expect(authService.getCurrentUser).toHaveBeenCalledTimes(2),
    );

    act(() => notify());

    await act(async () => {
      resolveFirst(makeUser("Admin"));
    });

    await waitFor(() =>
      expect(result.current.user?.workspaces[0].role).toBe("Member"),
    );

    expect(authService.getCurrentUser).toHaveBeenCalledTimes(3);
    expect(result.current.status).toBe("authenticated");
  });

  it("rejects a response belonging to another account", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Member"))
      .mockResolvedValueOnce(makeUser("Owner", "different-user"));

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() =>
      expect(result.current.status).toBe("authenticated"),
    );

    await act(async () => notify());

    expect(result.current.user?.id).toBe("ownership-user");
    expect(result.current.user?.workspaces[0].role).toBe("Member");
  });
});
