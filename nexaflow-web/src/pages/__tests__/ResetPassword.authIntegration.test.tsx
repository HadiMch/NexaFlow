import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { AxiosError } from "axios";

import AuthProvider from "../../context/AuthProvider";
import { useAuth } from "../../context/AuthContext";

import ResetPassword from "../ResetPassword";

import { authService } from "../../services/authService";
import { passwordRecoveryService } from "../../services/passwordRecoveryService";

import {
  clearPasswordResetVerification,
} from "../../services/passwordResetVerificationSession";

import {
  captureVerification,
  submitReset,
  PATH,
} from "./passwordResetPageTestUtils";

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

vi.mock("../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    confirmPasswordReset: vi.fn(),
  },
}));

vi.mock("../../services/sessionBroadcast", () => ({
  broadcastSessionEnd: vi.fn(),
  subscribeToSessionBroadcast: vi.fn(() => () => undefined),
}));

const authenticatedUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
  email: "test@example.com",
  workspaces: [],
};

function unauthorized() {
  return new AxiosError(
    "Unauthorized",
    "ERR_BAD_RESPONSE",
    undefined,
    undefined,
    {
      status: 401,
      statusText: "Unauthorized",
      headers: {},
      config: { headers: {} } as never,
      data: {},
    },
  );
}

function SessionObserver() {
  const { status, user } = useAuth();

  return (
    <>
      <p data-testid="auth-status">{status}</p>
      <p data-testid="auth-user">{user?.id ?? "none"}</p>
    </>
  );
}

describe("Password recovery authentication integration", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearPasswordResetVerification();

    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockResolvedValue({
      message: "Success",
      requiresReauthentication: true,
    });

    captureVerification();
  });

  afterEach(() => {
    cleanup();
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  it.each([true, false])(
    "reconciles authentication based on server revocation: %s",
    async (revoked) => {
      const getCurrentUser = vi.mocked(authService.getCurrentUser);

      getCurrentUser.mockResolvedValueOnce(authenticatedUser);

      if (revoked) {
        getCurrentUser.mockRejectedValueOnce(unauthorized());
      } else {
        getCurrentUser.mockResolvedValueOnce(authenticatedUser);
      }

      render(
        <MemoryRouter initialEntries={[PATH]}>
          <AuthProvider>
            <SessionObserver />
            <ResetPassword />
          </AuthProvider>
        </MemoryRouter>,
      );

      await screen.findByText("Reset your password");

      await submitReset();

      await screen.findByText("Password reset successfully");

      await waitFor(() => {
        expect(screen.getByTestId("auth-status")).toHaveTextContent(
          revoked ? "anonymous" : "authenticated",
        );
      });

      expect(screen.getByTestId("auth-user")).toHaveTextContent(
        revoked ? "none" : authenticatedUser.id,
      );

      expect(getCurrentUser).toHaveBeenCalledTimes(2);
      expect(authService.logout).not.toHaveBeenCalled();
    },
  );
});
