import { beforeEach, describe, expect, it, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { act, screen, waitFor } from "@testing-library/react";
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

describe("AuthProvider cross-tab synchronization", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    broadcastState.listeners = [];
    clearWorkspace();
  });

  it("clears an idle tab when another tab ends its session", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);

    await act(async () => {
      for (const listener of broadcastState.listeners) {
        listener();
      }
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
    expect(getWorkspaceId()).toBeNull();

    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("does not rebroadcast a stale logout after receiving a cross-tab event", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);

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

    await act(async () => {
      for (const listener of broadcastState.listeners) {
        listener();
      }
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).not.toHaveBeenCalled();

    await act(async () => {
      resolveLogout();
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });
});
