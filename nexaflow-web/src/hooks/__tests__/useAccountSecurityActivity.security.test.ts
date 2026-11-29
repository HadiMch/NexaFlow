import {
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

import {
  act,
  renderHook,
  waitFor,
} from "@testing-library/react";

import useAccountSecurityActivity from "../useAccountSecurityActivity";

import {
  accountSecurityActivityService,
} from "../../services/accountSecurityActivityService";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

import type {
  AccountSecurityEventPage,
} from "../../types/accountSecurityActivity";

import {
  createActivityPage,
  successfulSignIn,
} from "../../components/account/__tests__/securityActivityTestUtils";

vi.mock("../../services/accountSecurityActivityService", () => ({
  accountSecurityActivityService: {
    list: vi.fn(),
  },
}));

describe("Security activity request security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    resetSessionExpiration();
  });

  it("cancels pending requests on unmount", async () => {
    let signal: AbortSignal | undefined;

    vi.mocked(accountSecurityActivityService.list)
      .mockImplementation((_page, _size, value) => {
        signal = value;
        return new Promise(() => {});
      });

    const { unmount } = renderHook(
      () => useAccountSecurityActivity(),
    );

    await waitFor(() => {
      expect(signal?.aborted).toBe(false);
    });

    unmount();

    expect(signal?.aborted).toBe(true);
  });

  it("rejects data from an outdated authentication generation", async () => {
    let resolve!: (page: AccountSecurityEventPage) => void;

    vi.mocked(accountSecurityActivityService.list)
      .mockImplementation(() => new Promise((complete) => {
        resolve = complete;
      }));

    const { result } = renderHook(
      () => useAccountSecurityActivity(),
    );

    await waitFor(() => {
      expect(accountSecurityActivityService.list)
        .toHaveBeenCalledOnce();
    });

    resetSessionExpiration();

    await act(async () => {
      resolve(createActivityPage([successfulSignIn]));
    });

    expect(result.current.items).toEqual([]);
    expect(result.current.loaded).toBe(false);
  });

  it("cancels the previous request when refreshing", async () => {
    let previousSignal: AbortSignal | undefined;

    vi.mocked(accountSecurityActivityService.list)
      .mockImplementationOnce((_page, _size, signal) => {
        previousSignal = signal;
        return new Promise(() => {});
      })
      .mockResolvedValueOnce(
        createActivityPage([successfulSignIn]),
      );

    const { result } = renderHook(
      () => useAccountSecurityActivity(),
    );

    await waitFor(() => {
      expect(previousSignal?.aborted).toBe(false);
    });

    act(() => {
      result.current.refresh();
    });

    await waitFor(() => {
      expect(result.current.loaded).toBe(true);
    });

    expect(previousSignal?.aborted).toBe(true);

    expect(result.current.items)
      .toEqual([successfulSignIn]);
  });
});
