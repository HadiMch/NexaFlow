import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import { useAuth } from "../../context/AuthContext";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

describe("Login Remember me", () => {
  const login = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();
    login.mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue({
      user: null,
      status: "anonymous",
      login,
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });
  });

  function renderLogin() {
    return render(
      <MemoryRouter>
        <Login />
      </MemoryRouter>,
    );
  }

  async function submitLogin(remember: boolean) {
    renderLogin();

    const user = userEvent.setup();

    await user.type(
      screen.getByLabelText("Email address"),
      "test@example.com",
    );

    await user.type(
      screen.getByLabelText("Password"),
      "ValidPassword!2026",
    );

    if (remember) {
      await user.click(
        screen.getByRole("checkbox", {
          name: "Remember me on this device",
        }),
      );
    }

    await user.click(
      screen.getByRole("button", { name: "Sign in" }),
    );
  }

  it("is unchecked by default", () => {
    renderLogin();

    expect(screen.getByRole("checkbox", {
      name: "Remember me on this device",
    })).not.toBeChecked();
  });

  it("keeps Remember me concise without additional explanatory copy", () => {
    renderLogin();

    expect(screen.getByRole("checkbox", {
      name: "Remember me on this device",
    })).toBeInTheDocument();

    expect(screen.queryByText(/stay signed in for up to 30 days/i))
      .not.toBeInTheDocument();

    expect(screen.queryByText(/avoid using this on shared devices/i))
      .not.toBeInTheDocument();
  });

  it("preserves temporary authentication by default", async () => {
    await submitLogin(false);

    expect(login).toHaveBeenCalledExactlyOnceWith({
      email: "test@example.com",
      password: "ValidPassword!2026",
    });
  });

  it("requests persistence only after explicit selection", async () => {
    await submitLogin(true);

    expect(login).toHaveBeenCalledExactlyOnceWith({
      email: "test@example.com",
      password: "ValidPassword!2026",
      rememberMe: true,
    });
  });

  it("does not submit when toggling the checkbox", async () => {
    renderLogin();

    const user = userEvent.setup();

    await user.click(screen.getByRole("checkbox", {
      name: "Remember me on this device",
    }));

    expect(login).not.toHaveBeenCalled();
  });
});
