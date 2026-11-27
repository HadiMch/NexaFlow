import { beforeEach, describe, expect, it, vi } from "vitest";
import { act } from "@testing-library/react";

import { passwordRecoveryService } from "../../services/passwordRecoveryService";

import {
  password,
  verification,
  successfulResponse,
  setupConfirmation,
} from "./passwordResetConfirmationTestUtils";

vi.mock("../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    confirmPasswordReset: vi.fn(),
  },
}));

describe("Password reset confirmation behavior", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("submits only the intended verification and passwords", async () => {
    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockResolvedValue(successfulResponse);

    const { result, onCompleted } = setupConfirmation();

    await act(async () => {
      await result.current.submit();
    });

    expect(
      passwordRecoveryService.confirmPasswordReset,
    ).toHaveBeenCalledExactlyOnceWith(
      {
        ...verification,
        newPassword: password,
        confirmNewPassword: password,
      },
      expect.any(AbortSignal),
    );

    expect(onCompleted).toHaveBeenCalledOnce();
    expect(result.current.newPassword).toBe("");
    expect(result.current.confirmNewPassword).toBe("");
    expect(result.current.submitting).toBe(false);
  });

  it("rejects mismatched passwords before contacting the API", async () => {
    const { result } = setupConfirmation();

    act(() => {
      result.current.setConfirmNewPassword("DifferentPassword!2026");
    });

    await act(async () => {
      await result.current.submit();
    });

    expect(
      passwordRecoveryService.confirmPasswordReset,
    ).not.toHaveBeenCalled();
  });

  it("prevents concurrent duplicate confirmation", async () => {
    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockResolvedValue(successfulResponse);

    const { result, onCompleted } = setupConfirmation();

    await act(async () => {
      await Promise.all([
        result.current.submit(),
        result.current.submit(),
        result.current.submit(),
      ]);
    });

    expect(
      passwordRecoveryService.confirmPasswordReset,
    ).toHaveBeenCalledOnce();

    expect(onCompleted).toHaveBeenCalledOnce();
  });

  it("clears both passwords after rejected confirmation", async () => {
    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockRejectedValue(new Error("Sensitive error"));

    const { result, onCompleted } = setupConfirmation();

    await act(async () => {
      await result.current.submit();
    });

    expect(result.current.newPassword).toBe("");
    expect(result.current.confirmNewPassword).toBe("");
    expect(result.current.submitting).toBe(false);
    expect(result.current.error).not.toContain("Sensitive");
    expect(result.current.error).not.toBe("");

    expect(onCompleted).not.toHaveBeenCalled();
  });
});
