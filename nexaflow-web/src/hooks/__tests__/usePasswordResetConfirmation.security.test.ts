import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act } from "@testing-library/react";

import { passwordRecoveryService } from "../../services/passwordRecoveryService";

import {
  capturePasswordResetVerification,
  clearPasswordResetVerification,
} from "../../services/passwordResetVerificationSession";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

import {
  setupConfirmation,
  successfulResponse,
} from "./passwordResetConfirmationTestUtils";

vi.mock("../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    confirmPasswordReset: vi.fn(),
  },
}));

function delayConfirmation() {
  let resolve!: (value: typeof successfulResponse) => void;

  vi.mocked(
    passwordRecoveryService.confirmPasswordReset,
  ).mockImplementation(() =>
    new Promise((done) => {
      resolve = done;
    }),
  );

  return () => resolve(successfulResponse);
}

describe("Password reset confirmation security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearPasswordResetVerification();
    resetSessionExpiration();
  });

  afterEach(() => {
    clearPasswordResetVerification();
    resetSessionExpiration();
    window.history.replaceState(null, "", "/");
  });

  it("ignores completion from an outdated authentication session", async () => {
    const release = delayConfirmation();
    const { result, onCompleted } = setupConfirmation();

    let pending!: Promise<void>;

    act(() => {
      pending = result.current.submit();
    });

    resetSessionExpiration();

    await act(async () => {
      release();
      await pending;
    });

    expect(onCompleted).not.toHaveBeenCalled();
    expect(result.current.newPassword).toBe("");
  });

  it("ignores completion after verification credentials change", async () => {
    const release = delayConfirmation();
    const { result, onCompleted } = setupConfirmation();

    let pending!: Promise<void>;

    act(() => {
      pending = result.current.submit();
    });

    window.history.replaceState(
      null,
      "",
      "/account/reset-password#requestId=37e40bd7-36d1-48b7-9fb4-808bc85d2c01&token=NewVerification",
    );

    capturePasswordResetVerification();

    await act(async () => {
      release();
      await pending;
    });

    expect(onCompleted).not.toHaveBeenCalled();
  });

  it("aborts confirmation on unmount and ignores late completion", async () => {
    const release = delayConfirmation();

    const { result, onCompleted, unmount } = setupConfirmation();

    let pending!: Promise<void>;

    act(() => {
      pending = result.current.submit();
    });

    const signal = vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mock.calls[0][1];

    expect(signal?.aborted).toBe(false);

    unmount();

    expect(signal?.aborted).toBe(true);

    await act(async () => {
      release();
      await pending;
    });

    expect(onCompleted).not.toHaveBeenCalled();
  });
});
