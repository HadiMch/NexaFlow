import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";

import AuthProvider from "../AuthProvider";
import { useAuth } from "../AuthContext";
import { useWorkspacePermissions } from "../../hooks/useWorkspacePermissions";
import { authService } from "../../services/authService";
import type { AuthenticatedUser } from "../../services/authService";
import {
  clearWorkspace,
  getWorkspaceId,
} from "../../services/workspaceSelection";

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

const workspaceA = "11111111-1111-4111-8111-111111111111";
const workspaceB = "22222222-2222-4222-8222-222222222222";

function makeUser(
  role: string,
  includeFirstWorkspace = true,
): AuthenticatedUser {
  return {
    sessionId: "1234567890abcdef1234567890abcdef", id: "role-refresh-user",
    email: "roles@example.com",
    workspaces: [
      ...(includeFirstWorkspace
        ? [
            {
              id: workspaceA,
              name: "Workspace A",
              role,
            },
          ]
        : []),
      {
        id: workspaceB,
        name: "Workspace B",
        role: "Member",
      },
    ],
  };
}

function wrapper({ children }: { children: ReactNode }) {
  return <AuthProvider>{children}</AuthProvider>;
}

function useRoleState() {
  const auth = useAuth();
  const permissions = useWorkspacePermissions();

  return { auth, permissions };
}

describe("AuthProvider workspace role refresh", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    clearWorkspace();
  });

  it("removes Delete permission after Admin demotion", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Admin"))
      .mockResolvedValueOnce(makeUser("Member"));

    const { result } = renderHook(useRoleState, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    expect(result.current.permissions.canDelete).toBe(true);
    expect(getWorkspaceId()).toBe(workspaceA);

    await act(async () => {
      await result.current.auth.refreshSession();
    });

    expect(result.current.auth.status).toBe("authenticated");
    expect(result.current.permissions.role).toBe("Member");
    expect(result.current.permissions.canDelete).toBe(false);
    expect(getWorkspaceId()).toBe(workspaceA);
  });

  it("grants Delete permission after Member promotion", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Member"))
      .mockResolvedValueOnce(makeUser("Admin"));

    const { result } = renderHook(useRoleState, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    expect(result.current.permissions.canDelete).toBe(false);

    await act(async () => {
      await result.current.auth.refreshSession();
    });

    expect(result.current.auth.status).toBe("authenticated");
    expect(result.current.permissions.role).toBe("Admin");
    expect(result.current.permissions.canDelete).toBe(true);
  });

  it("selects an authorized workspace after membership revocation", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Admin"))
      .mockResolvedValueOnce(makeUser("Member", false));

    const { result } = renderHook(useRoleState, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    expect(getWorkspaceId()).toBe(workspaceA);

    await act(async () => {
      await result.current.auth.refreshSession();
    });

    expect(result.current.auth.status).toBe("authenticated");
    expect(getWorkspaceId()).toBe(workspaceB);
    expect(result.current.permissions.workspaceId).toBe(workspaceB);
    expect(result.current.permissions.canDelete).toBe(false);
    expect(result.current.auth.user?.workspaces).toHaveLength(1);
  });

  it("removes workspace permissions when all memberships are revoked", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(makeUser("Admin"))
      .mockResolvedValueOnce({
        ...makeUser("Member"),
        workspaces: [],
      });

    const { result } = renderHook(useRoleState, { wrapper });

    await waitFor(() => {
      expect(result.current.auth.status).toBe("authenticated");
    });

    await act(async () => {
      await result.current.auth.refreshSession();
    });

    expect(getWorkspaceId()).toBeNull();
    expect(result.current.permissions.canDelete).toBe(false);
    expect(result.current.permissions.role).toBeNull();
    expect(result.current.auth.user?.workspaces).toHaveLength(0);
  });
});
