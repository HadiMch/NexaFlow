import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import useOwnershipTransferAction from "../useOwnershipTransferAction";

import {
  executeOwnershipTransferAction,
} from "../../../services/executeOwnershipTransferAction";

vi.mock("../../../services/executeOwnershipTransferAction", () => ({
  executeOwnershipTransferAction: vi.fn(),
}));

const action = {
  type: "cancel" as const,
  transferId: "transfer",
};

describe("ownership transfer action hook", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("refreshes authoritative state after success", async () => {
    const refresh = vi.fn();
    const completed = vi.fn().mockResolvedValue(undefined);

    const { result } = renderHook(() =>
      useOwnershipTransferAction(
        "workspace", "owner", refresh, completed,
      ),
    );

    await act(async () => {
      expect(await result.current.execute(action)).toBe(true);
    });

    expect(refresh).toHaveBeenCalledOnce();
    expect(completed).toHaveBeenCalledOnce();
    expect(result.current.success).toContain("successfully");
    expect(result.current.submitting).toBe(false);
  });

  it("refreshes after failure without retrying", async () => {
    vi.mocked(executeOwnershipTransferAction)
      .mockRejectedValue(new Error("Private information"));

    const refresh = vi.fn();
    const completed = vi.fn().mockResolvedValue(undefined);

    const { result } = renderHook(() =>
      useOwnershipTransferAction(
        "workspace", "owner", refresh, completed,
      ),
    );

    await act(async () => {
      expect(await result.current.execute(action)).toBe(false);
    });

    expect(executeOwnershipTransferAction).toHaveBeenCalledOnce();
    expect(refresh).toHaveBeenCalledOnce();
    expect(completed).not.toHaveBeenCalled();
    expect(result.current.error).not.toContain("Private information");
    expect(result.current.submitting).toBe(false);
  });

  it("distinguishes mutation success from synchronization failure", async () => {
    const refresh = vi.fn();
    const completed = vi.fn().mockRejectedValue(new Error("Failed"));

    const { result } = renderHook(() =>
      useOwnershipTransferAction(
        "workspace", "owner", refresh, completed,
      ),
    );

    await act(async () => {
      expect(await result.current.execute(action)).toBe(true);
    });

    expect(result.current.success).toContain("completed");
    expect(result.current.error).toContain("Synchronization failed");
    expect(executeOwnershipTransferAction).toHaveBeenCalledOnce();
  });
});
