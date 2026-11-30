import { fireEvent, render, screen, waitFor } from "@testing-library/react";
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

const authenticatedUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "account-user",
  email: "current@example.com",
  workspaces: [],
};

const confirm = vi.fn();
const discard = vi.fn();

function renderPage() {
  return render(
    <MemoryRouter>
      <ConfirmEmailChange />
    </MemoryRouter>,
  );
}

describe("ConfirmEmailChange behavior", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(useAuth).mockReturnValue({
      status: "authenticated",
      user: authenticatedUser,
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

    confirm.mockResolvedValue(true);
  });

  it("displays the authenticated account", () => {
    renderPage();

    expect(screen.getByText(
      "Signed in as current@example.com",
    )).toBeInTheDocument();
  });

  it("does not automatically confirm on mount", () => {
    renderPage();

    expect(confirm).not.toHaveBeenCalled();
  });

  it("requires explicit confirmation", async () => {
    renderPage();

    fireEvent.click(screen.getByRole("button", {
      name: "Confirm email change",
    }));

    await waitFor(() => {
      expect(confirm).toHaveBeenCalledTimes(1);
    });
  });

  it("warns that existing sessions will end", () => {
    renderPage();

    expect(screen.getByText(
      /All existing sessions will be signed out/,
    )).toBeInTheDocument();
  });

  it("shows the completed state", () => {
    vi.mocked(useEmailChangeConfirmation).mockReturnValue({
      hasVerification: false,
      confirming: false,
      completed: true,
      error: "",
      confirm,
      discard,
    });

    renderPage();

    expect(screen.getByRole("heading", {
      name: "Email address changed",
    })).toBeInTheDocument();

    expect(screen.getByRole("link", {
      name: "Sign in with your new email",
    })).toHaveAttribute("href", "/login");
  });

  it("shows guidance when verification is unavailable", () => {
    vi.mocked(useEmailChangeConfirmation).mockReturnValue({
      hasVerification: false,
      confirming: false,
      completed: false,
      error: "",
      confirm,
      discard,
    });

    renderPage();

    expect(screen.getByRole("heading", {
      name: "Verification link unavailable",
    })).toBeInTheDocument();

    expect(screen.getByRole("link", {
      name: "My Account",
    })).toHaveAttribute("href", "/account");

    expect(confirm).not.toHaveBeenCalled();
  });

  it("discards verification when cancelled", () => {
    renderPage();

    fireEvent.click(screen.getByRole("button", {
      name: "Cancel",
    }));

    expect(discard).toHaveBeenCalledTimes(1);
    expect(confirm).not.toHaveBeenCalled();
  });
});
