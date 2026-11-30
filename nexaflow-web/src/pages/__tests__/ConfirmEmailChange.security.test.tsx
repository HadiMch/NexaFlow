import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";

import ConfirmEmailChange from "../ConfirmEmailChange";
import { useAuth } from "../../context/AuthContext";
import useEmailChangeConfirmation from "../../hooks/useEmailChangeConfirmation";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../hooks/useEmailChangeConfirmation", () => ({
  default: vi.fn(),
}));

const confirm = vi.fn();
const discard = vi.fn();

function renderPage() {
  return render(
    <MemoryRouter>
      <ConfirmEmailChange />
    </MemoryRouter>,
  );
}

describe("ConfirmEmailChange security", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(useAuth).mockReturnValue({
      status: "authenticated",
      user: {
        sessionId: "1234567890abcdef1234567890abcdef", id: "account-user",
        email: "current@example.com",
        workspaces: [],
      },
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    vi.mocked(useEmailChangeConfirmation).mockReturnValue({
      hasVerification: true,
      confirming: false,
      completed: false,
      error: "",
      confirm,
      discard,
    });
  });

  it("requires sign-in before confirmation", () => {
    vi.mocked(useAuth).mockReturnValue({
      status: "anonymous",
      user: null,
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    renderPage();

    expect(screen.getByRole("heading", {
      name: "Sign in to verify your email",
    })).toBeInTheDocument();

    expect(screen.getByRole("link", {
      name: "Continue to sign in",
    })).toHaveAttribute("href", "/login");

    expect(screen.queryByRole("button", {
      name: "Confirm email change",
    })).not.toBeInTheDocument();

    expect(confirm).not.toHaveBeenCalled();
  });

  it("does not require workspace membership", () => {
    renderPage();

    expect(screen.getByRole("button", {
      name: "Confirm email change",
    })).toBeEnabled();
  });

  it("prevents interaction during confirmation", () => {
    vi.mocked(useEmailChangeConfirmation).mockReturnValue({
      hasVerification: true,
      confirming: true,
      completed: false,
      error: "",
      confirm,
      discard,
    });

    renderPage();

    expect(screen.getByRole("button", {
      name: "Cancel",
    })).toBeDisabled();

    expect(screen.getByRole("button", {
      name: /Confirm email change/i,
    })).toBeDisabled();
  });

  it("does not expose confirmation during session initialization", () => {
    vi.mocked(useAuth).mockReturnValue({
      status: "loading",
      user: null,
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    renderPage();

    expect(screen.getByRole("status")).toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: "Confirm email change",
    })).not.toBeInTheDocument();
  });

  it("blocks confirmation when authentication cannot be verified", () => {
    vi.mocked(useAuth).mockReturnValue({
      status: "error",
      user: null,
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    renderPage();

    expect(screen.getByRole("heading", {
      name: "Unable to verify your session",
    })).toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: "Confirm email change",
    })).not.toBeInTheDocument();
  });

  it("displays controlled verification errors", () => {
    vi.mocked(useEmailChangeConfirmation).mockReturnValue({
      hasVerification: true,
      confirming: false,
      completed: false,
      error: "The verification link is invalid or has expired.",
      confirm,
      discard,
    });

    renderPage();

    expect(screen.getByRole("alert")).toHaveTextContent(
      "The verification link is invalid or has expired.",
    );
  });
});
