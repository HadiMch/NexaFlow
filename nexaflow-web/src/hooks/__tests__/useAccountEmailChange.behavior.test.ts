import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useAccountEmailChange from "../useAccountEmailChange";

import { accountEmailChangeService } from "../../services/accountEmailChangeService";

import {
  CURRENT_EMAIL,
  NEW_EMAIL,
  CURRENT_PASSWORD,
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
  captureSessionGeneration: () => 1,
  isCurrentSessionGeneration: () => true,
}));

describe("useAccountEmailChange behavior", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("starts with empty fields and no pending operation", () => {
    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    expect(result.current.newEmail).toBe("");
    expect(result.current.currentPassword).toBe("");
    expect(result.current.saving).toBe(false);
    expect(result.current.error).toBe("");
    expect(result.current.expiresAt).toBeNull();
    expect(result.current.validation.isValid).toBe(false);
  });

  it("rejects invalid input without contacting the API", async () => {
    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    await act(async () => {
      expect(
        await result.current.requestEmailChange(),
      ).toBe(false);
    });

    expect(
      accountEmailChangeService.requestEmailChange,
    ).not.toHaveBeenCalled();
  });

  it("submits valid input and clears sensitive fields", async () => {
    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockResolvedValue(REQUEST_RESPONSE);

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    await act(async () => {
      expect(
        await result.current.requestEmailChange(),
      ).toBe(true);
    });

    expect(
      accountEmailChangeService.requestEmailChange,
    ).toHaveBeenCalledWith(
      {
        newEmail: NEW_EMAIL,
        currentPassword: CURRENT_PASSWORD,
      },
      expect.any(AbortSignal),
    );

    expect(result.current.newEmail).toBe("");
    expect(result.current.currentPassword).toBe("");
    expect(result.current.requestedEmail).toBe(NEW_EMAIL);
    expect(result.current.expiresAt).toBe(
      REQUEST_RESPONSE.expiresAt,
    );
    expect(result.current.saving).toBe(false);
    expect(result.current.error).toBe("");
  });

  it("clears the password after unsuccessful submission", async () => {
    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockRejectedValue(new Error("Sensitive internal error"));

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    await act(async () => {
      expect(
        await result.current.requestEmailChange(),
      ).toBe(false);
    });

    expect(result.current.newEmail).toBe(NEW_EMAIL);
    expect(result.current.currentPassword).toBe("");
    expect(result.current.error).not.toContain("Sensitive");
    expect(result.current.error).not.toBe("");
    expect(result.current.saving).toBe(false);
  });

  it("resets all input fields", () => {
    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    act(() => result.current.reset());

    expect(result.current.newEmail).toBe("");
    expect(result.current.currentPassword).toBe("");
    expect(result.current.error).toBe("");
    expect(result.current.hasInput).toBe(false);
  });

  it("clears the previous success state when reset", async () => {
    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockResolvedValue(REQUEST_RESPONSE);

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    await act(async () => {
      await result.current.requestEmailChange();
    });

    act(() => result.current.reset());

    expect(result.current.expiresAt).toBeNull();
    expect(result.current.requestedEmail).toBe("");
  });

  it("prevents duplicate submissions", async () => {
    const deferred =
      createDeferred<typeof REQUEST_RESPONSE>();

    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockReturnValue(deferred.promise);

    const { result } = renderHook(() =>
      useAccountEmailChange(CURRENT_EMAIL),
    );

    fillEmailChangeFields(result.current);

    let first!: Promise<boolean>;

    act(() => {
      first = result.current.requestEmailChange();
    });

    expect(result.current.saving).toBe(true);

    await act(async () => {
      expect(
        await result.current.requestEmailChange(),
      ).toBe(false);
    });

    expect(
      accountEmailChangeService.requestEmailChange,
    ).toHaveBeenCalledTimes(1);

    await act(async () => {
      deferred.resolve(REQUEST_RESPONSE);
      expect(await first).toBe(true);
    });

    expect(result.current.saving).toBe(false);
  });
});
