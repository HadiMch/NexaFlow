import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, screen } from "@testing-library/react";

import { useAuth } from "../../context/AuthContext";

import { passwordRecoveryService } from "../../services/passwordRecoveryService";

import {
  broadcastSessionEnd,
} from "../../services/sessionBroadcast";

import {
  clearPasswordResetVerification,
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

describe("Password recovery session reconciliation", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearPasswordResetVerification();
  });

  afterEach(() => {
    cleanup();
    clearPasswordResetVerification();
    window.history.replaceState(null, "", "/");
  });

  it.each(["anonymous", "authenticated"] as const)(
    "verifies the current session after successful %s recovery",
    async (status) => {
      const auth = createAuth(status);
      vi.mocked(useAuth).mockReturnValue(auth);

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

      expect(auth.refreshSession).toHaveBeenCalledOnce();
      expect(broadcastSessionEnd).toHaveBeenCalledOnce();

      expect(auth.logout).not.toHaveBeenCalled();
      expect(auth.login).not.toHaveBeenCalled();
    },
  );

  it("does not initiate session reconciliation after rejection", async () => {
    const auth = createAuth("authenticated");

    vi.mocked(useAuth).mockReturnValue(auth);

    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockRejectedValue(new Error("Rejected"));

    captureVerification();
    renderResetPage();

    await submitReset();

    expect(await screen.findByRole("alert"))
      .toBeInTheDocument();

    expect(auth.refreshSession).not.toHaveBeenCalled();
    expect(auth.logout).not.toHaveBeenCalled();
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });
});
