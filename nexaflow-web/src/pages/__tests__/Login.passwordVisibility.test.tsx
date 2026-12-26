import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import { useAuth } from "../../context/AuthContext";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/accountPasskeyService", () => ({
  accountPasskeyService: {
    isSupported: () => true,
  },
}));

describe("Login password visibility", () => {
  const login = vi.fn();
  const loginWithPasskey = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();

    login.mockResolvedValue(undefined);
    loginWithPasskey.mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue({
      user: null,
      status: "anonymous",
      login,
      loginWithPasskey,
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

  it("masks the password by default", () => {
    renderLogin();

    expect(screen.getByLabelText("Password"))
      .toHaveAttribute("type", "password");

    expect(screen.getByRole("button", {
      name: "Show password",
    })).toBeInTheDocument();
  });

  it("reveals and hides the password", async () => {
    renderLogin();

    const user = userEvent.setup();
    const password = screen.getByLabelText("Password");

    await user.type(password, "ValidPassword!2026");

    await user.click(screen.getByRole("button", {
      name: "Show password",
    }));

    expect(password).toHaveAttribute("type", "text");

    await user.click(screen.getByRole("button", {
      name: "Hide password",
    }));

    expect(password).toHaveAttribute("type", "password");
    expect(password).toHaveValue("ValidPassword!2026");
  });

  it("does not submit authentication when toggling visibility", async () => {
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

    await user.click(screen.getByRole("button", {
      name: "Show password",
    }));

    expect(login).not.toHaveBeenCalled();
  });

  it("masks the password again when signing in", async () => {
    renderLogin();

    const user = userEvent.setup();
    const password = screen.getByLabelText("Password");

    await user.type(
      screen.getByLabelText("Email address"),
      "test@example.com",
    );

    await user.type(password, "ValidPassword!2026");

    await user.click(screen.getByRole("button", {
      name: "Show password",
    }));

    await user.click(screen.getByRole("button", {
      name: "Sign in",
    }));

    expect(login).toHaveBeenCalledWith({
      email: "test@example.com",
      password: "ValidPassword!2026",
    });

    expect(password).toHaveAttribute("type", "password");
  });

  it("silently handles passkey cancellation and restores the button", async () => {
    loginWithPasskey.mockRejectedValueOnce(
      new Error("Passkey sign-in was cancelled."),
    );

    renderLogin();

    const user = userEvent.setup();
    const passkeyButton = screen.getByRole("button", {
      name: "Continue with a passkey",
    });

    await user.click(passkeyButton);

    await waitFor(() => {
      expect(loginWithPasskey).toHaveBeenCalledOnce();
      expect(passkeyButton).toBeEnabled();
    });

    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("shows a friendly message instead of raw WebAuthn errors", async () => {
    const rawBrowserError =
      "The operation either timed out or was not allowed. See WebAuthn privacy considerations.";

    loginWithPasskey.mockRejectedValueOnce(
      new Error(rawBrowserError),
    );

    renderLogin();

    const user = userEvent.setup();

    await user.click(
      screen.getByRole("button", {
        name: "Continue with a passkey",
      }),
    );

    const alert = await screen.findByRole("alert");

    expect(alert).toHaveTextContent(
      "We couldn't verify this passkey. Please try again or sign in with your email and password.",
    );

    expect(alert).not.toHaveTextContent(rawBrowserError);
  });
  it("preserves password manager autocomplete support", () => {
    renderLogin();

    expect(screen.getByLabelText("Password"))
      .toHaveAttribute("autocomplete", "current-password");

    expect(screen.getByLabelText("Email address"))
      .toHaveAttribute("autocomplete", "username");
  });

  it("automatically dismisses friendly passkey errors after eight seconds", async () => {
    vi.useFakeTimers();

    try {
      loginWithPasskey.mockRejectedValueOnce(
        new Error("The operation either timed out or was not allowed."),
      );

      renderLogin();

      fireEvent.click(screen.getByRole("button", {
        name: "Continue with a passkey",
      }));

      const attempt = loginWithPasskey.mock.results[0]?.value as Promise<void>;

      await act(async () => {
        await attempt.catch(() => undefined);
      });

      expect(screen.getByRole("alert")).toHaveTextContent(
        "We couldn't verify this passkey.",
      );

      await act(async () => {
        await vi.advanceTimersByTimeAsync(8000);
      });

      expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    } finally {
      vi.useRealTimers();
    }
  });
});
