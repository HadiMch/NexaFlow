import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";

import AuthProvider from "../AuthProvider";
import { useAuth } from "../AuthContext";
import { authService } from "../../services/authService";
import type { AuthenticatedUser } from "../../services/authService";
import { notifyWorkspaceAccessDenied } from "../../services/apiSecurity/workspaceAccessEvents";
import { clearWorkspace, getWorkspaceId } from "../../services/workspaceSelection";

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

const firstWorkspace = "11111111-1111-4111-8111-111111111111";
const secondWorkspace = "22222222-2222-4222-8222-222222222222";

function makeUser(
  id: string,
  workspaceId: string,
): AuthenticatedUser {
  return {
    sessionId: "1234567890abcdef1234567890abcdef", id,
    email: `${id}@example.com`,
    workspaces: [
      {
        id: workspaceId,
        name: `Workspace ${id}`,
        role: "Member",
      },
    ],
  };
}

function wrapper({ children }: { children: ReactNode }) {
  return <AuthProvider>{children}</AuthProvider>;
}

describe("Workspace refresh authentication races", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    clearWorkspace();
  });

  it("ignores a delayed workspace refresh after logout", async () => {
    const firstUser = makeUser("first-user", firstWorkspace);

    let resolveOld!: (user: AuthenticatedUser) => void;

    const oldRequest = new Promise<AuthenticatedUser>((resolve) => {
      resolveOld = resolve;
    });

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(firstUser)
      .mockReturnValueOnce(oldRequest);

    vi.mocked(authService.logout).mockResolvedValue();

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() => {
      expect(result.current.status).toBe("authenticated");
    });

    act(() => {
      notifyWorkspaceAccessDenied();
      notifyWorkspaceAccessDenied();
      notifyWorkspaceAccessDenied();
    });

    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);

    await act(async () => {
      await result.current.logout();
    });

    expect(result.current.status).toBe("anonymous");

    await act(async () => {
      resolveOld(firstUser);
      await oldRequest;
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);
    expect(getWorkspaceId()).toBeNull();
  });

  it("allows a new account to refresh while an old request is pending", async () => {
    const firstUser = makeUser("first-user", firstWorkspace);
    const secondUser = makeUser("second-user", secondWorkspace);

    let resolveOld!: (user: AuthenticatedUser) => void;

    const oldRequest = new Promise<AuthenticatedUser>((resolve) => {
      resolveOld = resolve;
    });

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(firstUser)
      .mockReturnValueOnce(oldRequest)
      .mockResolvedValueOnce(secondUser);

    vi.mocked(authService.logout).mockResolvedValue();
    vi.mocked(authService.login).mockResolvedValue(secondUser);

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() => {
      expect(result.current.status).toBe("authenticated");
    });

    act(() => {
      notifyWorkspaceAccessDenied();
      notifyWorkspaceAccessDenied();
      notifyWorkspaceAccessDenied();
    });

    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);

    await act(async () => {
      await result.current.logout();
      await result.current.login({
        email: secondUser.email,
        password: "TestPassword",
      });
    });

    expect(result.current.user?.id).toBe(secondUser.id);
    expect(getWorkspaceId()).toBe(secondWorkspace);

    act(() => {
      notifyWorkspaceAccessDenied();
    });

    await waitFor(() => {
      expect(authService.getCurrentUser).toHaveBeenCalledTimes(3);
    });

    await act(async () => {
      resolveOld(firstUser);
      await oldRequest;
    });

    expect(result.current.status).toBe("authenticated");
    expect(authService.getCurrentUser).toHaveBeenCalledTimes(3);
    expect(result.current.user?.id).toBe(secondUser.id);
    expect(getWorkspaceId()).toBe(secondWorkspace);
  });
});
