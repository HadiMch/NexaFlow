import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook, waitFor } from "@testing-library/react";
import { AxiosError } from "axios";
import type { ReactNode } from "react";

import AuthProvider from "../AuthProvider";
import { useAuth } from "../AuthContext";
import { authService } from "../../services/authService";
import { broadcastSessionEnd } from "../../services/sessionBroadcast";
import {
  clearWorkspace,
  getWorkspaceId,
} from "../../services/workspaceSelection";
import { mockUser } from "./authTestUtils";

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

function unauthorized(): AxiosError {
  return new AxiosError(
    "Unauthorized",
    "ERR_BAD_RESPONSE",
    undefined,
    undefined,
    {
      data: {},
      status: 401,
      statusText: "Unauthorized",
      headers: {},
      config: { headers: {} } as never,
    },
  );
}

function wrapper({ children }: { children: ReactNode }) {
  return <AuthProvider>{children}</AuthProvider>;
}

describe("AuthProvider session recovery", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspace();
  });

  it("recovers after an initial network failure", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockRejectedValueOnce(new Error("Network unavailable"))
      .mockResolvedValueOnce(mockUser);

    const { result } = renderHook(() => useAuth(), {
      wrapper,
    });

    await waitFor(() => {
      expect(result.current.status).toBe("error");
    });

    await act(async () => {
      await result.current.refreshSession();
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.email).toBe(mockUser.email);
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("preserves authentication after a temporary refresh failure", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockRejectedValueOnce(new Error("Network unavailable"))
      .mockResolvedValueOnce(mockUser);

    const { result } = renderHook(() => useAuth(), {
      wrapper,
    });

    await waitFor(() => {
      expect(result.current.status).toBe("authenticated");
    });

    await act(async () => {
      await result.current.refreshSession();
    });

    expect(result.current.status).toBe("error");
    expect(result.current.user?.email).toBe(mockUser.email);

    await act(async () => {
      await result.current.refreshSession();
    });

    expect(result.current.status).toBe("authenticated");
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("clears a previously authenticated session when retry returns 401", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockRejectedValueOnce(new Error("Network unavailable"))
      .mockRejectedValueOnce(unauthorized());

    const { result } = renderHook(() => useAuth(), {
      wrapper,
    });

    await waitFor(() => {
      expect(result.current.status).toBe("authenticated");
    });

    await act(async () => {
      await result.current.refreshSession();
    });

    expect(result.current.status).toBe("error");

    await act(async () => {
      await result.current.refreshSession();
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).toHaveBeenCalledOnce();
  });
});
