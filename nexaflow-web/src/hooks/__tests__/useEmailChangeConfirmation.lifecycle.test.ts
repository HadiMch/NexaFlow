import { act, cleanup, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import useEmailChangeConfirmation from "../useEmailChangeConfirmation";

import {
  captureEmailChangeVerification,
  clearEmailChangeVerification,
} from "../../services/emailChangeVerificationSession";

import { accountEmailChangeService } from "../../services/accountEmailChangeService";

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

const PATH = "/account/confirm-email-change";

const REQUEST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";

function capture(token = "Synthetic_Verification-Token") {
  window.history.replaceState(
    null,
    "",
    `${PATH}#requestId=${REQUEST_ID}&token=${token}`,
  );

  captureEmailChangeVerification();
}

describe("confirmation credential lifecycle", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    clearEmailChangeVerification();
    capture();
  });

  afterEach(() => {
    cleanup();
    clearEmailChangeVerification();
    window.history.replaceState(null, "", "/");
  });

  it("immediately reflects externally cleared credentials", () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    expect(result.current.hasVerification).toBe(true);

    act(() => {
      clearEmailChangeVerification();
    });

    expect(result.current.hasVerification).toBe(false);
  });

  it("does not silently adopt replacement credentials", () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    act(() => {
      capture("Replacement_Verification-Token");
    });

    expect(result.current.hasVerification).toBe(false);
  });

  it("prevents submission after external credential cleanup", async () => {
    const { result } = renderHook(
      useEmailChangeConfirmation,
    );

    act(() => {
      clearEmailChangeVerification();
    });

    await act(async () => {
      expect(await result.current.confirm()).toBe(false);
    });

    expect(
      accountEmailChangeService.confirmEmailChange,
    ).not.toHaveBeenCalled();
  });
});
