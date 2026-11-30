import { act, renderHook } from "@testing-library/react";
import { AxiosError, CanceledError } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useEmailChangeConfirmation from "../useEmailChangeConfirmation";

import { accountEmailChangeService } from "../../services/accountEmailChangeService";

import {
  getEmailChangeVerification,
  clearEmailChangeVerification,
} from "../../services/emailChangeVerificationSession";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../../services/apiSecurity/sessionEvents";

import { createDeferred } from "./accountEmailChangeTestUtils";

vi.mock("../../context/AuthContext", () => ({
  useAuth: () => ({
    status: "authenticated",
    user: {
      sessionId: "1234567890abcdef1234567890abcdef", id: "account-user",
      email: "current@example.com",
      workspaces: [],
    },
  }),
}));

vi.mock("../../services/accountEmailChangeService", () => ({
  accountEmailChangeService: {
    confirmEmailChange: vi.fn(),
  },
}));

vi.mock("../../services/emailChangeVerificationSession", () => ({
  getEmailChangeVerification: vi.fn(),
  subscribeToEmailChangeVerification: () => () => {},
  getEmailChangeVerificationRevision: () => 0,
  clearEmailChangeVerification: vi.fn(),
}));

vi.mock("../../services/apiSecurity/sessionEvents", () => ({
  captureSessionGeneration: vi.fn(),
  isCurrentSessionGeneration: vi.fn(),
}));

const verification = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "Synthetic_Base64Url-Token123",
};

const successResponse = {
  message: "Email address changed successfully.",
  requiresReauthentication: true,
};

describe("useEmailChangeConfirmation security", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(
      getEmailChangeVerification,
    ).mockReturnValue(verification);

    vi.mocked(captureSessionGeneration).mockReturnValue(1);
    vi.mocked(isCurrentSessionGeneration).mockReturnValue(true);
  });

  it("does not display raw backend error details", async () => {
    const error = new AxiosError("Sensitive internal error");

    Object.assign(error, {
      response: {
        status: 400,
        data: {
          message: "Sensitive backend message",
          token: verification.token,
        },
      },
    });

    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockRejectedValue(error);

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(result.current.error).toBe(
      "The verification link is invalid or has expired.",
    );

    expect(result.current.error).not.toContain(verification.token);
    expect(result.current.hasVerification).toBe(true);

    expect(
      clearEmailChangeVerification,
    ).not.toHaveBeenCalled();
  });

  it("ignores errors from obsolete authentication sessions", async () => {
    vi.mocked(
      isCurrentSessionGeneration,
    ).mockReturnValue(false);

    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockRejectedValue(new Error("Old session error"));

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(result.current.error).toBe("");
    expect(result.current.completed).toBe(false);
  });

  it("suppresses cancellation errors", async () => {
    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockRejectedValue(new CanceledError());

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(result.current.error).toBe("");
    expect(result.current.confirming).toBe(false);
  });

  it("rejects a success response without reauthentication instruction", async () => {
    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockResolvedValue({
      message: "Unexpected response",
      requiresReauthentication: false,
    });

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(result.current.completed).toBe(false);
    expect(result.current.error).not.toBe("");

    expect(
      clearEmailChangeVerification,
    ).not.toHaveBeenCalled();
  });

  it("prevents discarding credentials during confirmation", async () => {
    const deferred = createDeferred<typeof successResponse>();

    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockImplementation(async (_request, onConfirmed) => {
      const response = await deferred.promise;

      onConfirmed?.();

      return response;
    });

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    let operation!: Promise<boolean>;

    act(() => {
      operation = result.current.confirm();
    });

    act(() => result.current.discard());

    expect(result.current.hasVerification).toBe(true);

    expect(
      clearEmailChangeVerification,
    ).not.toHaveBeenCalled();

    await act(async () => {
      deferred.resolve(successResponse);
      await operation;
    });
  });

  it("conditionally clears used credentials after unmount", async () => {
    const deferred = createDeferred<typeof successResponse>();

    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockImplementation(async (_request, onConfirmed) => {
      const response = await deferred.promise;

      onConfirmed?.();

      return response;
    });

    const { result, unmount } = renderHook(
      useEmailChangeConfirmation,
    );

    let operation!: Promise<boolean>;

    act(() => {
      operation = result.current.confirm();
    });

    unmount();

    deferred.resolve(successResponse);

    expect(await operation).toBe(true);

    expect(
      clearEmailChangeVerification,
    ).toHaveBeenCalledWith(verification);
  });
});
