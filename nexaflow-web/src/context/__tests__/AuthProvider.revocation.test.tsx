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

describe("AuthProvider server-revoked sessions", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspace();
  });

  it("broadcasts when session refresh confirms revocation", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockRejectedValueOnce(unauthorized());

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() => {
      expect(result.current.status).toBe("authenticated");
    });

    await act(async () => {
      await result.current.refreshSession();
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).toHaveBeenCalledOnce();
  });

  it("treats an HTTP 401 during logout as an ended session", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);
    vi.mocked(authService.logout).mockRejectedValue(unauthorized());

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() => {
      expect(result.current.status).toBe("authenticated");
    });

    await act(async () => {
      await expect(result.current.logout()).resolves.toBeUndefined();
    });

    expect(authService.logout).toHaveBeenCalledOnce();
    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).toHaveBeenCalledOnce();
  });

  it("does not broadcast when initial session check returns 401", async () => {
    vi.mocked(authService.getCurrentUser).mockRejectedValue(unauthorized());

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() => {
      expect(result.current.status).toBe("anonymous");
    });

    expect(result.current.user).toBeNull();
    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });
});
