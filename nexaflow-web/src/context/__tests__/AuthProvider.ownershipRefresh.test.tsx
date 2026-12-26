import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAuth } from "../AuthContext";
import { authService } from "../../services/authService";
import { clearWorkspace } from "../../services/workspaceSelection";

import {
  captureSessionGeneration,
} from "../../services/apiSecurity/sessionEvents";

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

describe("ownership authentication refresh", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspace();
  });

  it.each([
    ["Member", "Owner"],
    ["Admin", "Owner"],
    ["Owner", "Admin"],
  ])("synchronizes role %s to %s", async (before, after) => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser(before))
      .mockResolvedValueOnce(makeUser(after));

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() =>
      expect(result.current.status).toBe("authenticated"),
    );

    const generation = captureSessionGeneration();

    await act(async () => {
      await result.current.refreshSession({ preserveView: true });
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.workspaces[0].role).toBe(after);
    expect(captureSessionGeneration()).toBe(generation);
  });

  it("preserves authentication when synchronization fails", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Owner"))
      .mockRejectedValueOnce(new Error("Network unavailable"));

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() =>
      expect(result.current.status).toBe("authenticated"),
    );

    await act(async () => {
      await expect(
        result.current.refreshSession({ preserveView: true }),
      ).rejects.toThrow("Unable to synchronize authentication.");
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.workspaces[0].role).toBe("Owner");
  });
});
