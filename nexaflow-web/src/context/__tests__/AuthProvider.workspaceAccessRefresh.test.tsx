import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook, waitFor } from "@testing-library/react";
import { AxiosError } from "axios";
import type { ReactNode } from "react";

import AuthProvider from "../AuthProvider";
import { useAuth } from "../AuthContext";
import { useWorkspacePermissions } from "../../hooks/useWorkspacePermissions";
import { authService } from "../../services/authService";
import { notifyWorkspaceAccessDenied } from "../../services/apiSecurity/workspaceAccessEvents";
import { clearWorkspace, getWorkspaceId } from "../../services/workspaceSelection";
import type { AuthenticatedUser } from "../../services/authService";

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

const workspaceId = "11111111-1111-4111-8111-111111111111";

function makeUser(role: string): AuthenticatedUser {
  return {
    sessionId: "1234567890abcdef1234567890abcdef", id: "workspace-refresh-user",
    email: "refresh@example.com",
    workspaces: [
      {
        id: workspaceId,
        name: "Workspace A",
        role,
      },
    ],
  };
}

function wrapper({ children }: { children: ReactNode }) {
  return <AuthProvider>{children}</AuthProvider>;
}

function useStateUnderTest() {
  const auth = useAuth();
  const permissions = useWorkspacePermissions();

  return { auth, permissions };
}

describe("AuthProvider workspace-access refresh", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    clearWorkspace();
  });

  it("coalesces notifications into one trailing refresh and applies Admin demotion", async () => {
    const initial = makeUser("Admin");
    const updated = makeUser("Member");

    let resolveRefresh!: (user: AuthenticatedUser) => void;

    const pendingRefresh = new Promise<AuthenticatedUser>((resolve) => {
      resolveRefresh = resolve;
    });

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(initial)
      .mockImplementationOnce(() => pendingRefresh)
      .mockResolvedValueOnce(updated);

    const { result } = renderHook(useStateUnderTest, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    expect(result.current.permissions.canDelete).toBe(true);

    act(() => {
      notifyWorkspaceAccessDenied();
      notifyWorkspaceAccessDenied();
      notifyWorkspaceAccessDenied();
    });

    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);

    await act(async () => {
      resolveRefresh(updated);
      await pendingRefresh;
    });

    await waitFor(() => {
      expect(result.current.permissions.role).toBe("Member");
    });

    await waitFor(() => {
      expect(authService.getCurrentUser).toHaveBeenCalledTimes(3);
    });

    expect(result.current.permissions.canDelete).toBe(false);
    expect(result.current.auth.status).toBe("authenticated");
    expect(getWorkspaceId()).toBe(workspaceId);
  });

  it("preserves authentication when profile refresh has a network error", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Admin"))
      .mockRejectedValueOnce(new Error("Network unavailable"));

    const { result } = renderHook(useStateUnderTest, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    act(() => {
      notifyWorkspaceAccessDenied();
    });

    await waitFor(() => {
      expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);
    });

    expect(result.current.auth.status).toBe("authenticated");
    expect(result.current.permissions.canDelete).toBe(true);
  });

  it("ends authentication if profile refresh confirms HTTP 401", async () => {
    const unauthorized = new AxiosError(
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

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Admin"))
      .mockRejectedValueOnce(unauthorized);

    const { result } = renderHook(useStateUnderTest, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    act(() => {
      notifyWorkspaceAccessDenied();
    });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("anonymous");
    });

    expect(result.current.auth.user).toBeNull();
    expect(getWorkspaceId()).toBeNull();
  });

  it("clears the selected workspace after membership revocation", async () => {
    const initial = makeUser("Admin");

    const revoked: AuthenticatedUser = {
      ...initial,
      workspaces: [],
    };

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(initial)
      .mockResolvedValueOnce(revoked);

    const { result } = renderHook(useStateUnderTest, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    expect(getWorkspaceId()).toBe(workspaceId);

    act(() => {
      notifyWorkspaceAccessDenied();
    });

    await waitFor(() => {
      expect(getWorkspaceId()).toBeNull();
    });

    expect(result.current.auth.status).toBe("authenticated");
    expect(result.current.auth.user?.workspaces).toHaveLength(0);
    expect(result.current.permissions.canDelete).toBe(false);
    expect(result.current.permissions.role).toBeNull();
  });
});
