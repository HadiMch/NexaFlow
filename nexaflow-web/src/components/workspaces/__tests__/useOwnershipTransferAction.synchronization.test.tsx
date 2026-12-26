import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import useOwnershipTransferAction from "../useOwnershipTransferAction";

import {
  executeOwnershipTransferAction,
} from "../../../services/executeOwnershipTransferAction";

vi.mock("../../../services/executeOwnershipTransferAction", () => ({
  executeOwnershipTransferAction: vi.fn(),
}));

describe("ownership synchronization safeguards", () => {
  it("blocks further mutations after synchronization fails", async () => {
    vi.resetAllMocks();

    vi.mocked(executeOwnershipTransferAction)
      .mockResolvedValue(undefined);

    const completed = vi.fn().mockRejectedValue(
      new Error("Synchronization failed"),
    );

    const { result } = renderHook(() =>
      useOwnershipTransferAction(
        "workspace", "owner", vi.fn(), completed,
      ),
    );

    const action = {
      type: "cancel" as const,
      transferId: "transfer",
    };

    await act(async () => {
      expect(await result.current.execute(action)).toBe(true);
    });

    expect(result.current.error).toContain("Synchronization failed");

    await act(async () => {
      expect(await result.current.execute(action)).toBe(false);
    });

    expect(executeOwnershipTransferAction).toHaveBeenCalledOnce();
    expect(completed).toHaveBeenCalledOnce();
  });
});
