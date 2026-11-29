import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";

import { useAuth, type AuthContextValue } from "../../context/AuthContext";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

function mockAuth(
  login: AuthContextValue["login"],
): AuthContextValue {
  return {
    user: null,
    status: "anonymous",
    login,
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

function renderLogin() {
  return render(
    <MemoryRouter initialEntries={["/login"]}>
      <Routes>
        <Route path="/login" element={<Login />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe("Login lockout handling", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("shows the server-provided lockout countdown and disables login", async () => {
    const login = vi.fn().mockRejectedValue({
      isAxiosError: true,
      response: {
        status: 429,
        data: {
          code: "account_locked",
          retryAfterSeconds: 120,
        },
        headers: {},
      },
    });

    vi.mocked(useAuth).mockReturnValue(mockAuth(login));

    const user = userEvent.setup();

    renderLogin();

    await user.type(
      screen.getByLabelText("Email address"),
      "test@example.com",
    );

    await user.type(
      screen.getByLabelText("Password"),
      "WrongPassword!2026",
    );

    await user.click(screen.getByRole("button", { name: "Sign in" }));

    expect(
      await screen.findByText("02:00"),
    ).toBeInTheDocument();

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Too many unsuccessful sign-in attempts.",
    );

    expect(screen.getByLabelText("Email address")).toBeDisabled();
    expect(screen.getByLabelText("Password")).toBeDisabled();
    expect(screen.getByRole("button", { name: "Sign in" })).toBeDisabled();

    expect(login).toHaveBeenCalledOnce();
  });

  it("uses Retry-After when the response body omits the duration", async () => {
    const login = vi.fn().mockRejectedValue({
      isAxiosError: true,
      response: {
        status: 429,
        data: { code: "account_locked" },
        headers: { "retry-after": "60" },
      },
    });

    vi.mocked(useAuth).mockReturnValue(mockAuth(login));

    const user = userEvent.setup();

    renderLogin();

    await user.type(
      screen.getByLabelText("Email address"),
      "test@example.com",
    );

    await user.type(
      screen.getByLabelText("Password"),
      "WrongPassword!2026",
    );

    await user.click(screen.getByRole("button", { name: "Sign in" }));

    expect(
      await screen.findByText("01:00"),
    ).toBeInTheDocument();
  });
});