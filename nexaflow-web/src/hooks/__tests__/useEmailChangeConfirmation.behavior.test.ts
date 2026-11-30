import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useEmailChangeConfirmation from "../useEmailChangeConfirmation";

import { accountEmailChangeService } from "../../services/accountEmailChangeService";

import {
  getEmailChangeVerification,
  clearEmailChangeVerification,
} from "../../services/emailChangeVerificationSession";

import { useAuth } from "../../context/AuthContext";

import { createDeferred } from "./accountEmailChangeTestUtils";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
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
  captureSessionGeneration: () => 1,
  isCurrentSessionGeneration: () => true,
}));

const verification = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "Synthetic_Base64Url-Token123",
};

const successResponse = {
  message: "Email address changed successfully.",
  requiresReauthentication: true,
};

describe("useEmailChangeConfirmation behavior", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(useAuth).mockReturnValue({
      status: "authenticated",
      user: {
        sessionId: "1234567890abcdef1234567890abcdef", id: "account-user",
        email: "current@example.com",
        workspaces: [],
      },
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    vi.mocked(
      getEmailChangeVerification,
    ).mockReturnValue(verification);
  });

  it("does not automatically submit verification on mount", () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    expect(result.current.hasVerification).toBe(true);
    expect(result.current.confirming).toBe(false);
    expect(result.current.completed).toBe(false);

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).not.toHaveBeenCalled();
  });

  it("rejects confirmation without credentials", async () => {
    vi.mocked(
      getEmailChangeVerification,
    ).mockReturnValue(null);

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).not.toHaveBeenCalled();
  });

  it("requires an authenticated account", async () => {
    vi.mocked(useAuth).mockReturnValue({
      status: "anonymous",
      user: null,
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).not.toHaveBeenCalled();
  });

  it("confirms explicitly and clears used credentials", async () => {
    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockImplementation(async (_request, onConfirmed) => {
      onConfirmed?.();

      return successResponse;
    });

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(true);
    });

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).toHaveBeenCalledWith(verification, expect.any(Function));

    expect(
      clearEmailChangeVerification,
    ).toHaveBeenCalledWith(verification);

    expect(result.current.completed).toBe(true);
    expect(result.current.hasVerification).toBe(false);
    expect(result.current.confirming).toBe(false);
  });

  it("prevents duplicate confirmation requests", async () => {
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

    expect(result.current.confirming).toBe(true);

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).toHaveBeenCalledTimes(1);

    await act(async () => {
      deferred.resolve(successResponse);
      expect(await operation).toBe(true);
    });
  });

  it("discards credentials without contacting the API", () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    act(() => result.current.discard());

    expect(result.current.hasVerification).toBe(false);

    expect(
      clearEmailChangeVerification,
    ).toHaveBeenCalledTimes(1);

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).not.toHaveBeenCalled();
  });

  it("prevents reuse after successful confirmation", async () => {
    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockImplementation(async (_request, onConfirmed) => {
      onConfirmed?.();

      return successResponse;
    });

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      await result.current.confirm();
    });

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).toHaveBeenCalledTimes(1);
  });
});
