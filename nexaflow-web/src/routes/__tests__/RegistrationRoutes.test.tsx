import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";

import AppRoutes from "../AppRoutes";
import { useAuth } from "../../context/AuthContext";
import type { AuthContextValue } from "../../context/AuthContext";

import {
  clearRegistrationVerification,
  getRegistrationVerification,
} from "../../services/accountRegistrationVerificationSession";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/accountRegistrationVerificationSession", () => ({
  clearRegistrationVerification: vi.fn(),
  getRegistrationVerification: vi.fn(),
  captureRegistrationVerification: vi.fn(),
}));

function createAuth(
  status: AuthContextValue["status"],
): AuthContextValue {
  return {
    status,
    user: status === "authenticated"
      ? {
          sessionId: "1234567890abcdef1234567890abcdef",
          id: "test-user",
          email: "test@example.com",
          workspaces: [],
        }
      : null,
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

function renderRoute(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <AppRoutes />
    </MemoryRouter>,
  );
}

describe("Public account registration routes", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(getRegistrationVerification).mockReturnValue(null);
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it.each(["anonymous", "authenticated"] as const)(
    "allows %s access to registration",
    async (status) => {
      vi.mocked(useAuth).mockReturnValue(createAuth(status));

      renderRoute("/register");

      expect(
        await screen.findByRole("heading", {
          name: "Create your NexaFlow account",
        }),
      ).toBeInTheDocument();
    },
  );

  it.each(["anonymous", "authenticated"] as const)(
    "allows %s access to registration resend",
    async (status) => {
      vi.mocked(useAuth).mockReturnValue(createAuth(status));

      renderRoute("/register/resend");

      expect(
        await screen.findByRole("heading", {
          name: "Resend verification email",
        }),
      ).toBeInTheDocument();
    },
  );

  it.each(["anonymous", "authenticated"] as const)(
    "allows %s access to registration verification",
    async (status) => {
      vi.mocked(useAuth).mockReturnValue(createAuth(status));

      renderRoute("/account/verify-registration");

      expect(
        await screen.findByRole("heading", {
          name: "Verification link unavailable",
        }),
      ).toBeInTheDocument();
    },
  );

  it("does not render the protected workspace layout on registration pages", async () => {
    vi.mocked(useAuth).mockReturnValue(createAuth("anonymous"));

    renderRoute("/register");

    expect(
      await screen.findByRole("heading", {
        name: "Create your NexaFlow account",
      }),
    ).toBeInTheDocument();

    expect(
      screen.queryByText("Dashboard"),
    ).not.toBeInTheDocument();
  });

  it("does not clear an existing verification session merely by opening registration", async () => {
    vi.mocked(useAuth).mockReturnValue(createAuth("authenticated"));

    renderRoute("/register");

    expect(
      await screen.findByRole("heading", {
        name: "Create your NexaFlow account",
      }),
    ).toBeInTheDocument();

    expect(clearRegistrationVerification).not.toHaveBeenCalled();
  });
});
