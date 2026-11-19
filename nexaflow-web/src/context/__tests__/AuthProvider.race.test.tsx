import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { AxiosError } from "axios";
import { authService } from "../../services/authService";
import api from "../../services/api";
import {clearWorkspace,getWorkspaceId,} from "../../services/workspaceSelection";
import { mockUser, renderProvider } from "./authTestUtils";

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

describe("AuthProvider race conditions", () => {
  const originalAdapter = api.defaults.adapter;

  beforeEach(() => {vi.clearAllMocks();});

  afterEach(() => { api.defaults.adapter = originalAdapter; clearWorkspace(); });

  it("ignores an outdated initial session response", async () => {
    let rejectInitial: ((reason: unknown) => void) | undefined;

    const initialRequest = new Promise<typeof mockUser>((_, reject) => {rejectInitial = reject;});

    vi.mocked(authService.getCurrentUser).mockReturnValueOnce(initialRequest).mockResolvedValueOnce(mockUser);

    renderProvider();

    await userEvent.click(screen.getByRole("button", {name: "Refresh session",}),);
    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});
    await act(async () => {rejectInitial?.(new Error("Old request failed"));await initialRequest.catch(() => undefined);});

    expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);
    expect(screen.getByTestId("auth-email")).toHaveTextContent(mockUser.email);
  });


  it("does not restore a session after expiry when an older refresh completes", async () => {
    let resolveRefresh: ((value: typeof mockUser) => void) | undefined;

    const pendingRefresh = new Promise<typeof mockUser>((resolve) => {resolveRefresh = resolve;});

    vi.mocked(authService.getCurrentUser).mockResolvedValueOnce(mockUser).mockReturnValueOnce(pendingRefresh);

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});
    await userEvent.click(screen.getByRole("button", {name: "Refresh session",}),);

    api.defaults.adapter = async (config) => {
      throw new AxiosError(
        "Unauthorized",
        "ERR_BAD_RESPONSE",
        config,
        undefined,{
          data: {},
          status: 401,
          statusText: "Unauthorized",
          headers: {},
          config,
        },
      );
    };

    await act(async () => {await expect(api.get("/customers")).rejects.toBeInstanceOf(AxiosError);});

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    await act(async () => {resolveRefresh?.(mockUser);
    await pendingRefresh;
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(getWorkspaceId()).toBeNull();
  });


  it("does not restore authentication when an old session check finishes after logout", async () => {
    let resolveRefresh!: (value: typeof mockUser) => void;

    const pendingRefresh = new Promise<typeof mockUser>((resolve) => {
      resolveRefresh = resolve;
    });

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockReturnValueOnce(pendingRefresh);

    vi.mocked(authService.logout).mockResolvedValue();

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    await userEvent.click(
      screen.getByRole("button", { name: "Refresh session" }),
    );

    await userEvent.click(screen.getByRole("button", { name: "Logout" }));

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    });

    await act(async () => {
      resolveRefresh(mockUser);
      await pendingRefresh;
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
    expect(getWorkspaceId()).toBeNull();
  });

  it("does not allow an older login response to restore a logged-out session", async () => {
    let resolveLogin!: (value: typeof mockUser) => void;

    const pendingLogin = new Promise<typeof mockUser>((resolve) => {
      resolveLogin = resolve;
    });

    vi.mocked(authService.getCurrentUser).mockRejectedValue(
      new AxiosError("Unauthorized", "ERR_BAD_RESPONSE", undefined, undefined, {
        data: {},
        status: 401,
        statusText: "Unauthorized",
        headers: {},
        config: { headers: {} } as never,
      }),
    );

    vi.mocked(authService.login).mockReturnValue(pendingLogin);
    vi.mocked(authService.logout).mockResolvedValue();

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    });

    await userEvent.click(screen.getByRole("button", { name: "Login" }));
    await userEvent.click(screen.getByRole("button", { name: "Logout" }));

    await act(async () => {
      resolveLogin(mockUser);
      await pendingLogin;
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    expect(getWorkspaceId()).toBeNull();
  });

});