import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import useOwnershipTransferAction from "../useOwnershipTransferAction";

import {
  executeOwnershipTransferAction,
} from "../../../services/executeOwnershipTransferAction";

import {
  clearAccountSession,
  selectAccountSession,
} from "../../../services/apiSecurity/accountSessionSelection";

vi.mock("../../../services/executeOwnershipTransferAction", () => ({
  executeOwnershipTransferAction: vi.fn(),
}));

const action = {
  type: "accept" as const,
  transferId: "transfer",
  password: "ExamplePassword",
};

describe("ownership transfer action security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearAccountSession();
    selectAccountSession("11111111111111111111111111111111");
  });

  afterEach(() => clearAccountSession());

  it("prevents simultaneous submissions", async () => {
    let release!: () => void;

    vi.mocked(executeOwnershipTransferAction).mockImplementation(
      () => new Promise<void>((resolve) => { release = resolve; }),
    );

    const { result } = renderHook(() =>
      useOwnershipTransferAction(
        "workspace", "recipient", vi.fn(),
        vi.fn().mockResolvedValue(undefined),
      ),
    );

    await act(async () => {
      const first = result.current.execute(action);

      expect(await result.current.execute(action)).toBe(false);

      release();

      expect(await first).toBe(true);
    });

    expect(executeOwnershipTransferAction).toHaveBeenCalledOnce();
  });

  it("suppresses callbacks after an account change", async () => {
    let release!: () => void;

    vi.mocked(executeOwnershipTransferAction).mockImplementation(
      () => new Promise<void>((resolve) => { release = resolve; }),
    );

    const refresh = vi.fn();
    const completed = vi.fn().mockResolvedValue(undefined);

    const { result } = renderHook(() =>
      useOwnershipTransferAction(
        "workspace", "recipient", refresh, completed,
      ),
    );

    await act(async () => {
      const pending = result.current.execute(action);

      selectAccountSession("22222222222222222222222222222222");

      release();

      expect(await pending).toBe(false);
    });

    expect(refresh).not.toHaveBeenCalled();
    expect(completed).not.toHaveBeenCalled();
    expect(result.current.success).toBe("");
  });
});
