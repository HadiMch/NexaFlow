import { act, renderHook } from "@testing-library/react";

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

describe("confirmation operation ownership", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(
      getEmailChangeVerification,
    ).mockReturnValue(verification);

    vi.mocked(captureSessionGeneration).mockReturnValue(1);
    vi.mocked(isCurrentSessionGeneration).mockReturnValue(true);
  });

  it("does not accept confirmation from an outdated session", async () => {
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

    vi.mocked(
      isCurrentSessionGeneration,
    ).mockReturnValue(false);

    await act(async () => {
      deferred.resolve(successResponse);

      expect(await operation).toBe(false);
    });

    expect(result.current.completed).toBe(false);

    expect(
      clearEmailChangeVerification,
    ).not.toHaveBeenCalled();
  });

  it("rejects credentials removed after the hook mounted", async () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    vi.mocked(
      getEmailChangeVerification,
    ).mockReturnValue(null);

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(result.current.hasVerification).toBe(false);

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).not.toHaveBeenCalled();
  });

  it("rejects credentials replaced after the hook mounted", async () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    vi.mocked(
      getEmailChangeVerification,
    ).mockReturnValue({
      ...verification,
      token: "Replacement_Verification-Token",
    });

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).not.toHaveBeenCalled();

    expect(
      clearEmailChangeVerification,
    ).not.toHaveBeenCalled();
  });

  it("does not accept a response that bypasses the success callback", async () => {
    vi.mocked(
      accountEmailChangeService.confirmEmailChange,
    ).mockResolvedValue(successResponse);

    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(result.current.completed).toBe(false);

    expect(
      clearEmailChangeVerification,
    ).not.toHaveBeenCalled();
  });

  it("conditionally discards only the original credentials", () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    act(() => result.current.discard());

    expect(
      clearEmailChangeVerification,
    ).toHaveBeenCalledWith(verification);
  });
});
