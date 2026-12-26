import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";

import { useAuth, type AuthContextValue } from "../../context/AuthContext";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

function mockAuth(
  status: AuthContextValue["status"],
  login: AuthContextValue["login"],
): AuthContextValue {
  return {
    user: null,
    status,
    login,
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

function TestRoutes() {
  return (
    <MemoryRouter
      initialEntries={[
        {
          pathname: "/login",
          state: { from: "/customers" },
        },
      ]}
    >
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="/customers" element={<p>Customers destination</p>} />
      </Routes>
    </MemoryRouter>
  );
}

describe("Login navigation security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("does not navigate after a superseded login resolves", async () => {
    const login = vi.fn().mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue(mockAuth("anonymous", login));

    const user = userEvent.setup();

    render(<TestRoutes />);

    await user.type(screen.getByLabelText("Email address"), "test@example.com");

    await user.type(screen.getByLabelText("Password"), "ValidPassword!2026");

    await user.click(screen.getByRole("button", { name: "Sign in" }));

    await waitFor(() => {
      expect(login).toHaveBeenCalledOnce();
    });

    await waitFor(() => {
      expect(screen.getByRole("button", { name: "Sign in" })).toBeEnabled();
    });

    // The login promise resolved, but the provider never
    // confirmed a new authenticated session.
    expect(screen.getByRole("heading", { name: "Welcome to NexaFlow", level: 1 })).toBeInTheDocument();

    expect(screen.queryByText("Customers destination")).not.toBeInTheDocument();
  });

  it("navigates after authentication status is confirmed", async () => {
    const login = vi.fn().mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue(mockAuth("anonymous", login));

    const user = userEvent.setup();
    const { rerender } = render(<TestRoutes />);

    await user.type(screen.getByLabelText("Email address"), "test@example.com");

    await user.type(screen.getByLabelText("Password"), "ValidPassword!2026");

    await user.click(screen.getByRole("button", { name: "Sign in" }));

    await waitFor(() => {
      expect(login).toHaveBeenCalledOnce();
    });

    // Simulate the AuthProvider confirming authentication.
    vi.mocked(useAuth).mockReturnValue(mockAuth("authenticated", login));

    await act(async () => {
      rerender(<TestRoutes />);
    });

    expect(
      await screen.findByText("Customers destination"),
    ).toBeInTheDocument();
  });
});
