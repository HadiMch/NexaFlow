import { beforeEach, describe, expect, it, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { act, screen, waitFor } from "@testing-library/react";
import { AxiosError } from "axios";

import { authService } from "../../services/authService";
import {
  clearWorkspace,
  getWorkspaceId,
} from "../../services/workspaceSelection";
import { broadcastSessionEnd } from "../../services/sessionBroadcast";
import { mockUser, renderProvider } from "./authTestUtils";

const broadcastState = vi.hoisted(() => ({
  listeners: [] as Array<() => void>,
}));

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

vi.mock("../../services/sessionBroadcast", () => ({
  broadcastSessionEnd: vi.fn(),

  subscribeToSessionBroadcast: vi.fn((listener: () => void) => {
    broadcastState.listeners.push(listener);

    return () => {
      broadcastState.listeners = broadcastState.listeners.filter(
        (item) => item !== listener,
      );
    };
  }),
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

function receiveSessionEnd(): void {
  for (const listener of broadcastState.listeners) {
    listener();
  }
}

describe("AuthProvider cross-tab synchronization", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    broadcastState.listeners = [];
    clearWorkspace();
  });

  it("clears a revoked session after backend verification", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockRejectedValueOnce(unauthorized());

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);

    act(() => {
      receiveSessionEnd();
    });

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    });

    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
    expect(getWorkspaceId()).toBeNull();
    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("preserves a valid session after a stale broadcast", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    act(() => {
      receiveSessionEnd();
    });

    await waitFor(() => {
      expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent(
      "authenticated",
    );
    expect(screen.getByTestId("auth-email")).toHaveTextContent(mockUser.email);
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("does not rebroadcast an event during pending logout", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockRejectedValueOnce(unauthorized());

    let resolveLogout!: () => void;

    vi.mocked(authService.logout).mockImplementation(
      () =>
        new Promise<void>((resolve) => {
          resolveLogout = resolve;
        }),
    );

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    await userEvent.click(screen.getByRole("button", { name: "Logout" }));

    expect(authService.logout).toHaveBeenCalledOnce();

    act(() => {
      receiveSessionEnd();
    });

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    });

    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).not.toHaveBeenCalled();

    await act(async () => {
      resolveLogout();
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("ignores a delayed 401 after a newer login", async () => {
    let rejectVerification!: (reason: unknown) => void;

    const pendingVerification = new Promise<typeof mockUser>((_, reject) => {
      rejectVerification = reject;
    });

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockReturnValueOnce(pendingVerification);

    vi.mocked(authService.login).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    act(() => {
      receiveSessionEnd();
    });

    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);

    await userEvent.click(screen.getByRole("button", { name: "Login" }));

    await waitFor(() => {
      expect(authService.login).toHaveBeenCalledOnce();
    });

    await act(async () => {
      rejectVerification(unauthorized());
      await pendingVerification.catch(() => undefined);
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent(
      "authenticated",
    );
    expect(screen.getByTestId("auth-email")).toHaveTextContent(mockUser.email);
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("preserves authentication when verification has a network error", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockRejectedValueOnce(new Error("Network unavailable"));

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    act(() => {
      receiveSessionEnd();
    });

    await waitFor(() => {
      expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent(
      "authenticated",
    );
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });
});
