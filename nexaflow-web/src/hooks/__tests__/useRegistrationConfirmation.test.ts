import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import useRegistrationConfirmation from "../useRegistrationConfirmation";

import { accountRegistrationService } from "../../services/accountRegistrationService";

import {
  captureRegistrationVerification,
  clearRegistrationVerification,
  getRegistrationVerification,
} from "../../services/accountRegistrationVerificationSession";

import {
  clearAccountSession,
  selectAccountSession,
} from "../../services/apiSecurity/accountSessionSelection";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

vi.mock("../../services/accountRegistrationService", () => ({
  accountRegistrationService: {
    register: vi.fn(),
    confirm: vi.fn(),
    resend: vi.fn(),
  },
}));

const first = {
  requestId: "12345678-1234-1234-1234-123456789abc",
  token: "A".repeat(43),
};

const second = {
  requestId: "87654321-4321-4321-4321-cba987654321",
  token: "B".repeat(42) + "A",
};

const password = "StrongPassword123!";

function navigateTo(verification = first) {
  const encodedToken = btoa(verification.token)
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/, "");

  window.history.replaceState(
    null,
    "",
    `/account/verify-registration#requestId=${verification.requestId}&token=${encodedToken}`,
  );

  captureRegistrationVerification();
}

describe("useRegistrationConfirmation", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    clearRegistrationVerification();
    clearAccountSession();
    resetSessionExpiration();

    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    clearRegistrationVerification();
    clearAccountSession();
    resetSessionExpiration();

    window.history.replaceState(null, "", "/");
  });

  it("rejects submission without verification credentials", async () => {
    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    await act(async () => {
      expect(await result.current.submit(password)).toBe(false);
    });

    expect(result.current.error).toContain("verification link");
    expect(accountRegistrationService.confirm).not.toHaveBeenCalled();
  });

  it("rejects invalid passwords before making an API request", async () => {
    navigateTo();

    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    await act(async () => {
      expect(await result.current.submit("short")).toBe(false);
    });

    expect(accountRegistrationService.confirm).not.toHaveBeenCalled();
  });

  it("submits the captured verification credentials", async () => {
    navigateTo();

    vi.mocked(accountRegistrationService.confirm)
      .mockResolvedValue({
        message: "Account verified.",
        requiresSignIn: true,
      });

    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    await act(async () => {
      expect(await result.current.submit(password)).toBe(true);
    });

    expect(accountRegistrationService.confirm)
      .toHaveBeenCalledExactlyOnceWith(
        {
          requestId: first.requestId,
          token: first.token,
          password,
        },
        expect.any(AbortSignal),
      );

    expect(result.current.completed).toBe(true);
    expect(getRegistrationVerification()).toBeNull();
  });

  it("does not clear credentials if the server does not require sign-in", async () => {
    navigateTo();

    vi.mocked(accountRegistrationService.confirm)
      .mockResolvedValue({
        message: "Unexpected response.",
        requiresSignIn: false,
      });

    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    await act(async () => {
      expect(await result.current.submit(password)).toBe(false);
    });

    expect(result.current.completed).toBe(false);
    expect(result.current.error).not.toBe("");
    expect(getRegistrationVerification()).toEqual(first);
  });

  it("does not submit duplicate confirmation requests", async () => {
    navigateTo();

    let release!: (value: {
      message: string;
      requiresSignIn: boolean;
    }) => void;

    vi.mocked(accountRegistrationService.confirm)
      .mockImplementation(() => new Promise((resolve) => {
        release = resolve;
      }));

    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    let pending!: Promise<boolean>;

    act(() => {
      pending = result.current.submit(password);
    });

    await act(async () => {
      expect(await result.current.submit(password)).toBe(false);
    });

    expect(accountRegistrationService.confirm).toHaveBeenCalledOnce();

    await act(async () => {
      release({
        message: "Account verified.",
        requiresSignIn: true,
      });

      expect(await pending).toBe(true);
    });
  });

  it("preserves a newer verification link when an older request completes", async () => {
    navigateTo();

    let release!: (value: {
      message: string;
      requiresSignIn: boolean;
    }) => void;

    vi.mocked(accountRegistrationService.confirm)
      .mockImplementation(() => new Promise((resolve) => {
        release = resolve;
      }));

    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    let pending!: Promise<boolean>;

    act(() => {
      pending = result.current.submit(password);
    });

    act(() => {
      navigateTo(second);
    });

    await act(async () => {
      release({
        message: "Account verified.",
        requiresSignIn: true,
      });

      expect(await pending).toBe(false);
    });

    expect(getRegistrationVerification()).toEqual(second);
    expect(result.current.completed).toBe(false);
  });

  it("does not accept a response after the selected account changes", async () => {
    navigateTo();

    let release!: (value: {
      message: string;
      requiresSignIn: boolean;
    }) => void;

    vi.mocked(accountRegistrationService.confirm)
      .mockImplementation(() => new Promise((resolve) => {
        release = resolve;
      }));

    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    let pending!: Promise<boolean>;

    act(() => {
      pending = result.current.submit(password);
    });

    act(() => {
      selectAccountSession("1234567890abcdef1234567890abcdef");
    });

    await act(async () => {
      release({
        message: "Account verified.",
        requiresSignIn: true,
      });

      expect(await pending).toBe(false);
    });

    expect(result.current.completed).toBe(false);
    expect(getRegistrationVerification()).toEqual(first);

    clearAccountSession();
  });

  it("does not clear verification credentials after a failed request", async () => {
    navigateTo();

    vi.mocked(accountRegistrationService.confirm)
      .mockRejectedValue(new Error("Synthetic failure"));

    const { result } = renderHook(() =>
      useRegistrationConfirmation(),
    );

    await act(async () => {
      expect(await result.current.submit(password)).toBe(false);
    });

    expect(result.current.completed).toBe(false);
    expect(result.current.error).not.toBe("");
    expect(getRegistrationVerification()).toEqual(first);
  });
});
