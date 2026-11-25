import { beforeEach, describe, expect, it, vi } from "vitest";

import { act, renderHook } from "@testing-library/react";

import { CanceledError } from "axios";

import useAccountPassword from "../useAccountPassword";
import { accountService } from "../../services/accountService";

vi.mock("../../services/accountService", () => ({
  accountService: {
    changePassword: vi.fn(),
  },
}));

const CURRENT_PASSWORD = "CurrentPassword!2026";
const NEW_PASSWORD = "NewSecurePassword!2026";

function renderValidHook() {
  const hook = renderHook(() => useAccountPassword());

  act(() => {
    hook.result.current.setCurrentPassword(CURRENT_PASSWORD);
    hook.result.current.setNewPassword(NEW_PASSWORD);
    hook.result.current.setConfirmNewPassword(NEW_PASSWORD);
  });

  return hook;
}

describe("useAccountPassword", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountService.changePassword).mockResolvedValue(undefined);
  });

  it("initializes with empty password fields", () => {
    const { result } = renderHook(() => useAccountPassword());

    expect(result.current.currentPassword).toBe("");
    expect(result.current.newPassword).toBe("");
    expect(result.current.confirmNewPassword).toBe("");
    expect(result.current.saving).toBe(false);
    expect(result.current.error).toBe("");
    expect(result.current.hasPasswordInput).toBe(false);
    expect(result.current.validation.isValid).toBe(false);
  });

  it("does not submit invalid password requests", async () => {
    const { result } = renderHook(() => useAccountPassword());

    await act(async () => {
      await result.current.changePassword();
    });

    expect(accountService.changePassword).not.toHaveBeenCalled();
  });

  it("clears all password fields after a successful change", async () => {
    const { result } = renderValidHook();

    await act(async () => {
      await result.current.changePassword();
    });

    expect(accountService.changePassword).toHaveBeenCalledExactlyOnceWith({
      currentPassword: CURRENT_PASSWORD,
      newPassword: NEW_PASSWORD,
      confirmNewPassword: NEW_PASSWORD,
    });

    expect(result.current.hasPasswordInput).toBe(false);
    expect(result.current.saving).toBe(false);
    expect(result.current.error).toBe("");
  });

  it("prevents concurrent submissions", async () => {
    let release!: () => void;

    vi.mocked(accountService.changePassword).mockReturnValueOnce(
      new Promise<void>((resolve) => {
        release = resolve;
      }),
    );

    const { result } = renderValidHook();

    await act(async () => {
      const first = result.current.changePassword();
      const second = result.current.changePassword();

      expect(accountService.changePassword).toHaveBeenCalledOnce();

      release();

      await Promise.all([first, second]);
    });
  });

  it("prevents reset during an active submission", async () => {
    let release!: () => void;

    vi.mocked(accountService.changePassword).mockReturnValueOnce(
      new Promise<void>((resolve) => {
        release = resolve;
      }),
    );

    const { result } = renderValidHook();

    let pending!: Promise<void>;

    act(() => {
      pending = result.current.changePassword();
    });

    expect(result.current.saving).toBe(true);

    act(() => {
      result.current.reset();
    });

    expect(result.current.currentPassword).toBe(CURRENT_PASSWORD);

    expect(result.current.newPassword).toBe(NEW_PASSWORD);

    await act(async () => {
      release();
      await pending;
    });

    expect(result.current.hasPasswordInput).toBe(false);
  });

  it("clears the current password after a failed request", async () => {
    vi.mocked(accountService.changePassword).mockRejectedValueOnce(
      new Error("Network failure"),
    );

    const { result } = renderValidHook();

    await act(async () => {
      await result.current.changePassword();
    });

    expect(result.current.currentPassword).toBe("");
    expect(result.current.newPassword).toBe(NEW_PASSWORD);

    expect(result.current.error).toContain(
      "Unable to confirm the password change",
    );

    expect(result.current.saving).toBe(false);
  });

  it("handles canceled requests without displaying stale errors", async () => {
    vi.mocked(accountService.changePassword).mockRejectedValueOnce(
      new CanceledError(),
    );

    const { result } = renderValidHook();

    await act(async () => {
      await result.current.changePassword();
    });

    expect(result.current.error).toBe("");
    expect(result.current.saving).toBe(false);
  });

  it("resets password fields and previous errors", async () => {
    vi.mocked(accountService.changePassword).mockRejectedValueOnce(
      new Error("Network failure"),
    );

    const { result } = renderValidHook();

    await act(async () => {
      await result.current.changePassword();
    });

    expect(result.current.error).not.toBe("");

    act(() => {
      result.current.reset();
    });

    expect(result.current.hasPasswordInput).toBe(false);
    expect(result.current.error).toBe("");
  });
});
