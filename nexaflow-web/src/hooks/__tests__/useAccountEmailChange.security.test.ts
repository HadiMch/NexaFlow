import { act, renderHook } from "@testing-library/react";
import { CanceledError } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useAccountEmailChange from "../useAccountEmailChange";

import { accountEmailChangeService } from "../../services/accountEmailChangeService";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../../services/apiSecurity/sessionEvents";

import {
  CURRENT_EMAIL,
  NEW_EMAIL,
  REQUEST_RESPONSE,
  fillEmailChangeFields,
  createDeferred,
} from "./accountEmailChangeTestUtils";

vi.mock("../../services/accountEmailChangeService", () => ({
  accountEmailChangeService: {
    requestEmailChange: vi.fn(),
  },
}));

vi.mock("../../services/apiSecurity/sessionEvents", () => ({
  captureSessionGeneration: vi.fn(),
  isCurrentSessionGeneration: vi.fn(),
}));

describe("useAccountEmailChange security", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(captureSessionGeneration).mockReturnValue(1);
    vi.mocked(isCurrentSessionGeneration).mockReturnValue(true);
  });

  it("aborts the active request on unmount", async () => {
    const deferred =
      createDeferred<typeof REQUEST_RESPONSE>();

    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockReturnValue(deferred.promise);

    const { result, unmount } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    let operation!: Promise<boolean>;

    act(() => {
      operation = result.current.requestEmailChange();
    });

    const signal = vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mock.calls[0][1];

    expect(signal?.aborted).toBe(false);

    unmount();

    expect(signal?.aborted).toBe(true);

    deferred.resolve(REQUEST_RESPONSE);

    expect(await operation).toBe(false);
  });

  it("ignores successful responses from outdated sessions", async () => {
    const deferred =
      createDeferred<typeof REQUEST_RESPONSE>();

    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockReturnValue(deferred.promise);

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    let operation!: Promise<boolean>;

    act(() => {
      operation = result.current.requestEmailChange();
    });

    vi.mocked(
      isCurrentSessionGeneration,
    ).mockReturnValue(false);

    await act(async () => {
      deferred.resolve(REQUEST_RESPONSE);
      expect(await operation).toBe(false);
    });

    expect(result.current.expiresAt).toBeNull();
    expect(result.current.requestedEmail).toBe("");
    expect(result.current.currentPassword).toBe("");
    expect(result.current.saving).toBe(false);
  });

  it("ignores errors belonging to outdated sessions", async () => {
    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockRejectedValue(new Error("Outdated request"));

    vi.mocked(
      isCurrentSessionGeneration,
    ).mockReturnValue(false);

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    await act(async () => {
      expect(
        await result.current.requestEmailChange(),
      ).toBe(false);
    });

    expect(result.current.error).toBe("");
    expect(result.current.currentPassword).toBe("");
    expect(result.current.saving).toBe(false);
  });

  it("does not expose cancellation as a user-facing error", async () => {
    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockRejectedValue(new CanceledError());

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    await act(async () => {
      expect(
        await result.current.requestEmailChange(),
      ).toBe(false);
    });

    expect(result.current.error).toBe("");
    expect(result.current.currentPassword).toBe("");
    expect(result.current.saving).toBe(false);
  });

  it("prevents reset during an active request", async () => {
    const deferred =
      createDeferred<typeof REQUEST_RESPONSE>();

    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockReturnValue(deferred.promise);

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    let operation!: Promise<boolean>;

    act(() => {
      operation = result.current.requestEmailChange();
    });

    act(() => result.current.reset());

    expect(result.current.newEmail).toBe(NEW_EMAIL);
    expect(result.current.saving).toBe(true);

    await act(async () => {
      deferred.resolve(REQUEST_RESPONSE);
      await operation;
    });
  });
});
