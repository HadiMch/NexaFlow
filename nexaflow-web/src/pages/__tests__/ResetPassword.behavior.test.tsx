import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import { useAuth } from "../../context/AuthContext";

import { passwordRecoveryService } from "../../services/passwordRecoveryService";

import {
  clearPasswordResetVerification,
  getPasswordResetVerification,
} from "../../services/passwordResetVerificationSession";

import {
  captureVerification,
  createAuth,
  renderResetPage,
  submitReset,
} from "./passwordResetPageTestUtils";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    confirmPasswordReset: vi.fn(),
  },
}));

vi.mock("../../services/sessionBroadcast", () => ({
  broadcastSessionEnd: vi.fn(),
}));

describe("Reset password page behavior", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearPasswordResetVerification();
    vi.mocked(useAuth).mockReturnValue(createAuth());
  });

  afterEach(() => {
    cleanup();
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  it("displays guidance when verification is unavailable", () => {
    renderResetPage();

    expect(screen.getByText("Recovery link unavailable"))
      .toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Reset password" }),
    ).not.toBeInTheDocument();
  });

  it("allows anonymous users to reset their passwords", () => {
    captureVerification();
    renderResetPage();

    expect(screen.getByText("Reset your password"))
      .toBeInTheDocument();

    expect(screen.getByLabelText(/^new password/i))
      .toBeInTheDocument();
  });

  it("clears credentials when recovery is cancelled", async () => {
    captureVerification();
    renderResetPage();

    await userEvent.click(
      screen.getByRole("button", { name: "Cancel" }),
    );

    expect(getPasswordResetVerification()).toBeNull();

    expect(screen.getByText("Recovery request destination"))
      .toBeInTheDocument();

    expect(
      passwordRecoveryService.confirmPasswordReset,
    ).not.toHaveBeenCalled();
  });

  it("displays success and removes submitted credentials", async () => {
    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockResolvedValue({
      message: "Success",
      requiresReauthentication: true,
    });

    captureVerification();
    renderResetPage();

    await submitReset();

    expect(
      await screen.findByText("Password reset successfully"),
    ).toBeInTheDocument();

    expect(getPasswordResetVerification()).toBeNull();

    expect(
      screen.queryByLabelText(/^new password/i),
    ).not.toBeInTheDocument();
  });

  it("preserves verification for retry after a rejected password", async () => {
    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockRejectedValue(new Error("Private backend exception"));

    captureVerification();
    renderResetPage();

    await submitReset();

    expect(await screen.findByRole("alert"))
      .not.toHaveTextContent("Private backend exception");

    expect(getPasswordResetVerification()).not.toBeNull();

    expect(screen.getByLabelText(/^new password/i))
      .toHaveValue("");
  });
});
