import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";

import AppRoutes from "../AppRoutes";

import { useAuth } from "../../context/AuthContext";
import type { AuthContextValue } from "../../context/AuthContext";

import {
  clearPasswordResetVerification,
} from "../../services/passwordResetVerificationSession";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

function createAuth(
  status: AuthContextValue["status"],
): AuthContextValue {
  return {
    status,
    user: status === "authenticated"
      ? {
          sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
          email: "test@example.com",
          workspaces: [],
        }
      : null,
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

describe("Public password recovery routes", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearPasswordResetVerification();
  });

  afterEach(() => {
    clearPasswordResetVerification();
  });

  it.each(["anonymous", "authenticated"] as const)(
    "allows %s access to the recovery request page",
    async (status) => {
      vi.mocked(useAuth).mockReturnValue(createAuth(status));

      render(
        <MemoryRouter initialEntries={["/forgot-password"]}>
          <AppRoutes />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText("Forgot your password?"),
      ).toBeInTheDocument();
    },
  );

  it.each(["anonymous", "authenticated"] as const)(
    "allows %s access to the recovery confirmation page",
    async (status) => {
      vi.mocked(useAuth).mockReturnValue(createAuth(status));

      render(
        <MemoryRouter initialEntries={["/account/reset-password"]}>
          <AppRoutes />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText("Recovery link unavailable"),
      ).toBeInTheDocument();
    },
  );
});
