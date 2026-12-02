import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAuth } from "../AuthContext";
import { authService } from "../../services/authService";
import type { AuthenticatedUser } from "../../services/authService";

import {
  clearWorkspace,
  getWorkspaceId,
} from "../../services/workspaceSelection";

import {
  makeUser,
  wrapper,
} from "./ownershipRefreshTestUtils";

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

describe("ownership refresh logout races", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspace();
  });

  it("does not restore authentication after logout", async () => {
    let resolveOld!: (user: AuthenticatedUser) => void;

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Member"))
      .mockImplementationOnce(() => new Promise((resolve) => {
        resolveOld = resolve;
      }));

    vi.mocked(authService.logout).mockResolvedValue(undefined);

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() =>
      expect(result.current.status).toBe("authenticated"),
    );

    await act(async () => {
      const pending = result.current
        .refreshSession({ preserveView: true })
        .catch((error: unknown) => error);

      await result.current.logout();

      resolveOld(makeUser("Owner"));

      expect(await pending).toBeInstanceOf(Error);
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getWorkspaceId()).toBeNull();
  });

  it("cannot supersede an in-progress logout", async () => {
    let release!: () => void;

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Owner"));

    vi.mocked(authService.logout)
      .mockImplementationOnce(() => new Promise<void>((resolve) => {
        release = resolve;
      }));

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() =>
      expect(result.current.status).toBe("authenticated"),
    );

    await act(async () => {
      const logout = result.current.logout();

      await expect(
        result.current.refreshSession({ preserveView: true }),
      ).rejects.toThrow("Authentication is unavailable.");

      release();

      await logout;
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(authService.getCurrentUser).toHaveBeenCalledOnce();
  });
});
