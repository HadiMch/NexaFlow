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

describe("AuthProvider security", () => {
  const originalAdapter = api.defaults.adapter;

  beforeEach(() => {vi.clearAllMocks();});
  afterEach(() => {
    api.defaults.adapter = originalAdapter;
    clearWorkspace();
  });


  it("clears authentication and workspace after a business API 401", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);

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
    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");});

    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
    expect(getWorkspaceId()).toBeNull();
  });


  it("does not log out an authenticated user after HTTP 403", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});

    api.defaults.adapter = async (config) => {
      throw new AxiosError("Forbidden", "ERR_BAD_RESPONSE", config, undefined, {
        data: {},
        status: 403,
        statusText: "Forbidden",
        headers: {},
        config,
      });
    };

    await act(async () => {
      await expect(api.get("/customers")).rejects.toBeInstanceOf(AxiosError);
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);
    expect(screen.getByTestId("auth-email")).toHaveTextContent(mockUser.email);
    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);
  });


  it("clears the session when manual refresh returns 401", async () => {
    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockRejectedValueOnce(
        new AxiosError(
          "Unauthorized",
          "ERR_BAD_RESPONSE",
          undefined,
          undefined,{
            data: {},
            status: 401,
            statusText: "Unauthorized",
            headers: {},
            config: { headers: {} } as never,
          },
        ),
      );

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});
    await userEvent.click(screen.getByRole("button", {name: "Refresh session",}),);
    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");});

    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
    expect(getWorkspaceId()).toBeNull();
  });
});