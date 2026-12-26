import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useAccountRegistration from "../useAccountRegistration";
import useRegistrationResend from "../useRegistrationResend";

import {
  accountRegistrationService,
} from "../../services/accountRegistrationService";

vi.mock("../../services/accountRegistrationService", () => ({
  accountRegistrationService: {
    register: vi.fn(),
    resend: vi.fn(),
    confirm: vi.fn(),
  },
}));

const validRequest = {
  displayName: "Example User",
  email: "person@example.com",
  password: "StrongPassword123!",
  confirmPassword: "StrongPassword123!",
  workspaceName: "My Workspace",
};

describe("account registration submission", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("submits valid registration details", async () => {
    vi.mocked(accountRegistrationService.register)
      .mockResolvedValue({ message: "Accepted" });

    const { result } = renderHook(() => useAccountRegistration());

    await act(async () => {
      expect(await result.current.submit(validRequest)).toBe(true);
    });

    expect(accountRegistrationService.register)
      .toHaveBeenCalledExactlyOnceWith(
        validRequest,
        expect.any(AbortSignal),
      );

    expect(result.current.completed).toBe(true);
  });

  it.each([
    { email: "invalid" },
    { password: "short" },
    { confirmPassword: "different" },
    { workspaceName: "A".repeat(121) },
    { displayName: "" },
  ])("rejects invalid registration details", async (override) => {
    const { result } = renderHook(() => useAccountRegistration());

    await act(async () => {
      expect(await result.current.submit({
        ...validRequest,
        ...override,
      })).toBe(false);
    });

    expect(accountRegistrationService.register).not.toHaveBeenCalled();
  });

  it("does not automatically sign in after registration", async () => {
    vi.mocked(accountRegistrationService.register)
      .mockResolvedValue({ message: "Accepted" });

    const { result } = renderHook(() => useAccountRegistration());

    await act(async () => {
      await result.current.submit(validRequest);
    });

    expect(accountRegistrationService.confirm).not.toHaveBeenCalled();
    expect(result.current.completed).toBe(true);
  });
});

describe("registration resend", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("submits a trimmed email", async () => {
    vi.mocked(accountRegistrationService.resend)
      .mockResolvedValue({ message: "Accepted" });

    const { result } = renderHook(() => useRegistrationResend());

    await act(async () => {
      expect(await result.current.submit(
        " person@example.com ",
      )).toBe(true);
    });

    expect(accountRegistrationService.resend)
      .toHaveBeenCalledExactlyOnceWith(
        { email: "person@example.com" },
        expect.any(AbortSignal),
      );
  });

  it.each(["", " ", "invalid", "person@@example.com"])(
    "rejects invalid email",
    async (email) => {
      const { result } = renderHook(() => useRegistrationResend());

      await act(async () => {
        expect(await result.current.submit(email)).toBe(false);
      });

      expect(accountRegistrationService.resend).not.toHaveBeenCalled();
    },
  );
});
