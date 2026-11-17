import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { AxiosError } from "axios";
import { authService } from "../../services/authService";
import api from "../../services/api";
import { clearWorkspace } from "../../services/workspaceSelection";
import { mockUser, renderProvider } from "./authTestUtils";

vi.mock("../../services/authService", () => ({authService: {getCurrentUser: vi.fn(),login: vi.fn(),logout: vi.fn(),},}));

describe("AuthProvider session", () => {
  const originalAdapter = api.defaults.adapter;

  beforeEach(() => {vi.clearAllMocks();});
  afterEach(() => {api.defaults.adapter = originalAdapter;clearWorkspace();});

  it("restores an existing authenticated session", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});

    expect(screen.getByTestId("auth-email")).toHaveTextContent("test@example.com",);
  });


  it("treats HTTP 401 as an anonymous session", async () => {
    vi.mocked(authService.getCurrentUser).mockRejectedValue(
      new AxiosError("Unauthorized", "ERR_BAD_RESPONSE", undefined, undefined, {
        data: {},
        status: 401,
        statusText: "Unauthorized",
        headers: {},
        config: { headers: {} } as never,
      }),
    );

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");});
    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
  });


  it("preserves an error state when session verification fails", async () => {
    vi.mocked(authService.getCurrentUser).mockRejectedValue(new Error("Network unavailable"),);

      renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("error");});
    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
  });


  it("updates user state after a successful login", async () => {
    vi.mocked(authService.getCurrentUser).mockRejectedValue(
      new AxiosError("Unauthorized", "ERR_BAD_RESPONSE", undefined, undefined, {
        data: {},
        status: 401,
        statusText: "Unauthorized",
        headers: {},
        config: { headers: {} } as never,
      }),
    );

    vi.mocked(authService.login).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");});
    await userEvent.click(screen.getByRole("button", {name: "Login",}),);
    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});

    expect(screen.getByTestId("auth-email")).toHaveTextContent("test@example.com",);});


  it("clears user state after successful logout", async () => {
    vi.mocked(authService.getCurrentUser).mockResolvedValue(mockUser);
    vi.mocked(authService.logout).mockResolvedValue();

    renderProvider();

    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("authenticated",);});
    await userEvent.click(screen.getByRole("button", {name: "Logout",}),);
    await waitFor(() => {expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");});
    expect(screen.getByTestId("auth-email")).toHaveTextContent("none");
  });
});