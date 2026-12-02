import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import usePendingOwnershipTransfer from "../usePendingOwnershipTransfer";

import {
  workspaceOwnershipTransferService as service,
} from "../../../services/workspaceOwnershipTransferService";

import type {
  WorkspaceOwnershipTransfer,
} from "../../../types/workspaceOwnershipTransfer";

vi.mock("../../../services/workspaceOwnershipTransferService", () => ({
  workspaceOwnershipTransferService: {
    getPending: vi.fn(),
  },
}));

const transfer: WorkspaceOwnershipTransfer = {
  id: "transfer",
  workspaceId: "first",
  workspaceName: "Example",
  requestedByUserId: "owner",
  recipientUserId: "recipient",
  createdAt: "2026-12-01T10:00:00Z",
  expiresAt: "2026-12-02T10:00:00Z",
  isExpired: false,
};

describe("pending ownership transfer races", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("ignores a response from the previous workspace", async () => {
    let resolveOld!: (value: WorkspaceOwnershipTransfer) => void;

    vi.mocked(service.getPending)
      .mockImplementationOnce(() => new Promise((resolve) => {
        resolveOld = resolve;
      }))
      .mockResolvedValueOnce(null);

    const { result, rerender } = renderHook(
      ({ workspaceId }) =>
        usePendingOwnershipTransfer(workspaceId, "owner"),
      { initialProps: { workspaceId: "first" } },
    );

    rerender({ workspaceId: "second" });

    await waitFor(() => expect(result.current.ready).toBe(true));

    await act(async () => resolveOld(transfer));

    expect(result.current.transfer).toBeNull();
    expect(result.current.error).toBe(false);
  });

  it("aborts the previous request when refreshing", async () => {
    vi.mocked(service.getPending).mockResolvedValue(null);

    const { result } = renderHook(() =>
      usePendingOwnershipTransfer("first", "owner"),
    );

    await waitFor(() => expect(result.current.ready).toBe(true));

    const signal = vi.mocked(service.getPending).mock.calls[0][1];

    act(() => result.current.refresh());

    expect(signal?.aborted).toBe(true);

    await waitFor(() =>
      expect(service.getPending).toHaveBeenCalledTimes(2),
    );
  });

  it("aborts pending requests when unmounted", () => {
    vi.mocked(service.getPending).mockImplementation(
      () => new Promise(() => {}),
    );

    const { unmount } = renderHook(() =>
      usePendingOwnershipTransfer("first", "owner"),
    );

    const signal = vi.mocked(service.getPending).mock.calls[0][1];

    unmount();

    expect(signal?.aborted).toBe(true);
  });
});
