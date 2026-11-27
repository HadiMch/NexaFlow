import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook } from "@testing-library/react";

import usePasswordResetRequest from "../usePasswordResetRequest";
import { passwordRecoveryService } from "../../services/passwordRecoveryService";

vi.mock("../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    requestPasswordReset: vi.fn(),
  },
}));

describe("Password reset request validation", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it.each([
    "",
    " ",
    "invalid-email",
    "user@",
    "@example.com",
    "user@example",
    "first@example.com,second@example.com",
    "user name@example.com",
    "a".repeat(255) + "@example.com",
    "user@example.com" + String.fromCharCode(10),
    "user@example.com" + String.fromCharCode(0),
    "user@example.com" + String.fromCharCode(127),
    "user@example.com" + String.fromCharCode(133),
  ])("rejects invalid or unsafe email input", async (email) => {
    const { result } = renderHook(() => usePasswordResetRequest());

    act(() => {
      result.current.setEmail(email);
    });

    expect(result.current.isValid).toBe(false);

    await act(async () => {
      await result.current.submit();
    });

    expect(
      passwordRecoveryService.requestPasswordReset,
    ).not.toHaveBeenCalled();
  });

  it("accepts a valid email address", () => {
    const { result } = renderHook(() => usePasswordResetRequest());

    act(() => {
      result.current.setEmail("test@example.com");
    });

    expect(result.current.isValid).toBe(true);
  });

  it("trims surrounding spaces before submission", async () => {
    vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mockResolvedValue({ message: "Accepted" });

    const { result } = renderHook(() => usePasswordResetRequest());

    act(() => {
      result.current.setEmail("  test@example.com  ");
    });

    await act(async () => {
      await result.current.submit();
    });

    expect(
      passwordRecoveryService.requestPasswordReset,
    ).toHaveBeenCalledWith(
      { email: "test@example.com" },
      expect.any(AbortSignal),
    );
  });
});
