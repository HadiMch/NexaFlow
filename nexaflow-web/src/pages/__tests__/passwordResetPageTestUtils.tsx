import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";
import { vi } from "vitest";

import ResetPassword from "../ResetPassword";

import type { AuthContextValue } from "../../context/AuthContext";

import {
  capturePasswordResetVerification,
} from "../../services/passwordResetVerificationSession";

export const PATH = "/account/reset-password";

export const verification = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "SyntheticRecoveryToken",
};

export const password = "SecureRecoveryPassword!2026";

export function captureVerification() {
  window.history.replaceState(
    null,
    "",
    `${PATH}#requestId=${verification.requestId}&token=${verification.token}`,
  );

  capturePasswordResetVerification();
}

export function createAuth(
  status: AuthContextValue["status"] = "anonymous",
): AuthContextValue {
  return {
    status,
    user: status === "authenticated"
      ? {
          sessionId: "1234567890abcdef1234567890abcdef", id: "unrelated-account",
          email: "unrelated@example.com",
          workspaces: [],
        }
      : null,
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn().mockResolvedValue(undefined),
  };
}

export function renderResetPage() {
  return render(
    <MemoryRouter initialEntries={[PATH]}>
      <Routes>
        <Route path={PATH} element={<ResetPassword />} />
        <Route path="/login" element={<p>Login destination</p>} />
        <Route
          path="/forgot-password"
          element={<p>Recovery request destination</p>}
        />
      </Routes>
    </MemoryRouter>,
  );
}

export async function submitReset() {
  const user = userEvent.setup();

  await user.type(
    screen.getByLabelText(/^new password/i),
    password,
  );

  await user.type(
    screen.getByLabelText(/^confirm new password/i),
    password,
  );

  await user.click(
    screen.getByRole("button", { name: "Reset password" }),
  );
}
