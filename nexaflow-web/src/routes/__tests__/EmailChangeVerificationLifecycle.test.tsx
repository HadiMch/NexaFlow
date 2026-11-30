import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter, useNavigate } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import EmailChangeVerificationLifecycle from "../EmailChangeVerificationLifecycle";

import {
  captureEmailChangeVerification,
  clearEmailChangeVerification,
  getEmailChangeVerification,
} from "../../services/emailChangeVerificationSession";


import { useAuth } from "../../context/AuthContext";
import type { AuthContextValue } from "../../context/AuthContext";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

function createAuth(
  userId: string | null,
): AuthContextValue {
  return {
    status: userId ? "authenticated" : "anonymous",
    user: userId
      ? {
          sessionId: "1234567890abcdef1234567890abcdef", id: userId,
          email: `${userId}@example.com`,
          workspaces: [],
        }
      : null,
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

const PATH = "/account/confirm-email-change";
const REQUEST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const TOKEN = "Synthetic_Base64Url-Token123";

function NavigationControls() {
  const navigate = useNavigate();

  return (
    <>
      <button onClick={() => navigate("/account")}>
        Go to account
      </button>

      <button onClick={() => navigate("/login", {
        state: { from: PATH },
      })}>
        Verification login
      </button>

      <button onClick={() => navigate("/login")}>
        Ordinary login
      </button>

      <button onClick={() => navigate(PATH)}>
        Verification page
      </button>
    </>
  );
}

function renderLifecycle() {
  return render(
    <MemoryRouter initialEntries={[PATH]}>
      <EmailChangeVerificationLifecycle />
      <NavigationControls />
    </MemoryRouter>,
  );
}

describe("EmailChangeVerificationLifecycle", () => {
  beforeEach(() => {
    vi.mocked(useAuth).mockReturnValue(createAuth(null));
    clearEmailChangeVerification();

    window.history.replaceState(
      null,
      "",
      `${PATH}#requestId=${REQUEST_ID}&token=${TOKEN}`,
    );

    captureEmailChangeVerification();
  });

  afterEach(() => {
    clearEmailChangeVerification();
    window.history.replaceState(null, "", "/");
  });

  it("retains credentials on the verification page", () => {
    renderLifecycle();

    expect(getEmailChangeVerification()?.token).toBe(TOKEN);
  });

  it("clears credentials when leaving for My Account", () => {
    renderLifecycle();

    fireEvent.click(screen.getByRole("button", {
      name: "Go to account",
    }));

    expect(getEmailChangeVerification()).toBeNull();
  });

  it("preserves credentials through verification login", () => {
    renderLifecycle();

    fireEvent.click(screen.getByRole("button", {
      name: "Verification login",
    }));

    expect(getEmailChangeVerification()?.token).toBe(TOKEN);

    fireEvent.click(screen.getByRole("button", {
      name: "Verification page",
    }));

    expect(getEmailChangeVerification()?.token).toBe(TOKEN);
  });

  it("clears credentials during ordinary login navigation", () => {
    renderLifecycle();

    fireEvent.click(screen.getByRole("button", {
      name: "Ordinary login",
    }));

    expect(getEmailChangeVerification()).toBeNull();
  });

  it("does not restore discarded credentials when returning", () => {
    renderLifecycle();

    fireEvent.click(screen.getByRole("button", {
      name: "Go to account",
    }));

    fireEvent.click(screen.getByRole("button", {
      name: "Verification page",
    }));

    expect(getEmailChangeVerification()).toBeNull();
  });
});
