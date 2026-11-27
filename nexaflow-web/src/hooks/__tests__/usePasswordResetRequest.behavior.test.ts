import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, renderHook } from "@testing-library/react";

import usePasswordResetRequest from "../usePasswordResetRequest";
import { passwordRecoveryService } from "../../services/passwordRecoveryService";

vi.mock("../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    requestPasswordReset: vi.fn(),
  },
}));

function setup() {
  const hook = renderHook(() => usePasswordResetRequest());

  act(() => {
    hook.result.current.setEmail("test@example.com");
  });

  return hook;
}

describe("Password reset request lifecycle", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("clears the email after successful submission", async () => {
    vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mockResolvedValue({ message: "Accepted" });

    const { result } = setup();

    await act(async () => {
      await result.current.submit();
    });

    expect(result.current.completed).toBe(true);
    expect(result.current.email).toBe("");
    expect(result.current.submitting).toBe(false);
    expect(result.current.error).toBe("");
  });

  it("prevents simultaneous duplicate submissions", async () => {
    vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mockResolvedValue({ message: "Accepted" });

    const { result } = setup();

    await act(async () => {
      await Promise.all([
        result.current.submit(),
        result.current.submit(),
        result.current.submit(),
      ]);
    });

    expect(
      passwordRecoveryService.requestPasswordReset,
    ).toHaveBeenCalledOnce();
  });

  it("prevents another submission after completion", async () => {
    vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mockResolvedValue({ message: "Accepted" });

    const { result } = setup();

    await act(async () => {
      await result.current.submit();
    });

    act(() => {
      result.current.setEmail("another@example.com");
    });

    await act(async () => {
      await result.current.submit();
    });

    expect(
      passwordRecoveryService.requestPasswordReset,
    ).toHaveBeenCalledOnce();
  });

  it("does not expose raw server errors", async () => {
    vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mockRejectedValue(new Error("Sensitive server information"));

    const { result } = setup();

    await act(async () => {
      await result.current.submit();
    });

    expect(result.current.error).not.toContain("Sensitive");
    expect(result.current.error).not.toBe("");
    expect(result.current.completed).toBe(false);
    expect(result.current.submitting).toBe(false);
  });

  it("aborts an outstanding request when unmounted", async () => {
    let resolve!: (value: { message: string }) => void;

    vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mockImplementation(() =>
      new Promise((done) => {
        resolve = done;
      }),
    );

    const { result, unmount } = setup();

    let pending!: Promise<void>;

    act(() => {
      pending = result.current.submit();
    });

    const signal = vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mock.calls[0][1];

    expect(signal?.aborted).toBe(false);

    unmount();

    expect(signal?.aborted).toBe(true);

    await act(async () => {
      resolve({ message: "Accepted" });
      await pending;
    });
  });
});
