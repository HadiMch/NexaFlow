import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { authService } from "../../services/authService";
import {getWorkspaceId,clearWorkspace,} from "../../services/workspaceSelection";
import { broadcastSessionEnd } from "../../services/sessionBroadcast";
import { mockUser, renderProvider } from "./authTestUtils";

const broadcastState = vi.hoisted(() => ({listeners: [] as Array<() => void>,}));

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

    return () => {broadcastState.listeners = broadcastState.listeners.filter((item) => item !== listener,);};
  }),
}));


describe("AuthProvider cross-tab synchronization", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    broadcastState.listeners = [];
    clearWorkspace();
  });

  it("clears an idle tab when another tab ends its session", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);

    renderProvider();
    
    await waitFor(() => { expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",); });
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);

    await act(async () => {
      for (const listener of broadcastState.listeners) {
        listener();
      }
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
    expect(getWorkspaceId()).toBeNull();

    // Received messages must not loop across tabs.
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

    
  it("broadcasts after successful server logout", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);
    vi.mocked(authService.logout).mockResolvedValue();

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});
    await userEvent.click(screen.getByRole("button", {name: "Logout",}),);
    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");});

    expect(authService.logout).toHaveBeenCalledOnce();
    expect(broadcastSessionEnd).toHaveBeenCalledOnce();
  });
});