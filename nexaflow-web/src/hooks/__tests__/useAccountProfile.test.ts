import { beforeEach, describe, expect, it, vi } from "vitest";

import { act, renderHook, waitFor } from "@testing-library/react";

import { AxiosError } from "axios";

import useAccountProfile from "../useAccountProfile";
import { accountService } from "../../services/accountService";
import type { AccountProfile } from "../../types/account";

vi.mock("../../services/accountService", () => ({
  accountService: {
    getProfile: vi.fn(),
    updateProfile: vi.fn(),
  },
}));

const profile: AccountProfile = {
  id: "account-user",
  email: "account@example.com",
  firstName: "Test",
  lastName: "User",
  emailConfirmed: true,
  createdAt: "2026-11-20T10:00:00Z",
  lastLoginAt: null,
};

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;

  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });

  return { promise, resolve, reject };
}

describe("useAccountProfile", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountService.getProfile).mockResolvedValue(profile);
  });

  it("aborts profile loading when unmounted", async () => {
    const pending = deferred<AccountProfile>();

    vi.mocked(accountService.getProfile).mockReturnValueOnce(pending.promise);

    const { unmount } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(accountService.getProfile).toHaveBeenCalledOnce();
    });

    const signal = vi.mocked(accountService.getProfile).mock.calls[0][0];

    expect(signal?.aborted).toBe(false);

    unmount();

    expect(signal?.aborted).toBe(true);

    await act(async () => {
      pending.resolve(profile);
    });
  });

  it("prevents duplicate simultaneous profile updates", async () => {
    const pending = deferred<AccountProfile>();

    vi.mocked(accountService.updateProfile).mockReturnValueOnce(
      pending.promise,
    );

    const { result } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });

    let firstUpdate!: Promise<boolean>;
    let secondUpdate!: Promise<boolean>;

    act(() => {
      firstUpdate = result.current.updateProfile({
        firstName: "Updated",
        lastName: "User",
      });

      secondUpdate = result.current.updateProfile({
        firstName: "Duplicate",
        lastName: "User",
      });
    });

    await expect(secondUpdate).resolves.toBe(false);

    expect(accountService.updateProfile).toHaveBeenCalledOnce();

    await act(async () => {
      pending.resolve({
        ...profile,
        firstName: "Updated",
      });

      expect(await firstUpdate).toBe(true);
    });

    expect(result.current.saving).toBe(false);

    expect(result.current.profile?.firstName).toBe("Updated");
  });

  it("prevents refreshing during a pending profile update", async () => {
    const pending = deferred<AccountProfile>();

    vi.mocked(accountService.updateProfile).mockReturnValueOnce(
      pending.promise,
    );

    const { result } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });

    act(() => {
      void result.current.updateProfile({
        firstName: "Updated",
        lastName: "User",
      });

      result.current.reloadProfile();
    });

    expect(accountService.getProfile).toHaveBeenCalledOnce();

    await act(async () => {
      pending.resolve({
        ...profile,
        firstName: "Updated",
      });
    });

    expect(result.current.saving).toBe(false);
  });

  it("rejects names containing control characters", async () => {
    const { result } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });

    await act(async () => {
      const saved = await result.current.updateProfile({
        firstName: "Invalid\nName",
        lastName: "User",
      });

      expect(saved).toBe(false);
    });

    expect(accountService.updateProfile).not.toHaveBeenCalled();

    expect(result.current.error).toBe(
      "Valid profile information is required.",
    );
  });

  it("handles concurrent account modifications without retrying", async () => {
    const conflict = new AxiosError(
      "Conflict",
      "ERR_BAD_RESPONSE",
      undefined,
      undefined,
      {
        data: {},
        status: 409,
        statusText: "Conflict",
        headers: {},
        config: { headers: {} } as never,
      },
    );

    vi.mocked(accountService.updateProfile).mockRejectedValueOnce(conflict);

    const { result } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });

    await act(async () => {
      const saved = await result.current.updateProfile({
        firstName: "Updated",
        lastName: "User",
      });

      expect(saved).toBe(false);
    });

    expect(result.current.error).toBe(
      "Your account was modified. Refresh your profile and try again.",
    );

    expect(result.current.profile).toEqual(profile);

    expect(result.current.saving).toBe(false);

    expect(accountService.updateProfile).toHaveBeenCalledOnce();
  });

  it("updates only the display name and preserves existing names", async () => {
    vi.mocked(accountService.updateProfile).mockResolvedValueOnce({
      ...profile,
      displayName: "New Identity",
    });

    const { result } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });

    await act(async () => {
      expect(await result.current.updateProfile({
        displayName: "  New Identity  ",
      })).toBe(true);
    });

    expect(accountService.updateProfile).toHaveBeenCalledExactlyOnceWith({
      displayName: "New Identity",
    });

    expect(result.current.profile?.displayName).toBe("New Identity");
    expect(result.current.profile?.firstName).toBe(profile.firstName);
    expect(result.current.profile?.lastName).toBe(profile.lastName);
  });

  it.each([
    "",
    "   ",
    "Invalid\nName",
    "A".repeat(101),
  ])("rejects invalid display names: %j", async (displayName) => {
    const { result } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });

    await act(async () => {
      expect(await result.current.updateProfile({
        displayName,
      })).toBe(false);
    });

    expect(accountService.updateProfile).not.toHaveBeenCalled();
    expect(result.current.error).toBe(
      "Valid profile information is required.",
    );
  });

  it("rejects an empty profile update request", async () => {
    const { result } = renderHook(() => useAccountProfile());

    await waitFor(() => {
      expect(result.current.loading).toBe(false);
    });

    await act(async () => {
      expect(await result.current.updateProfile({})).toBe(false);
    });

    expect(accountService.updateProfile).not.toHaveBeenCalled();
  });

});
