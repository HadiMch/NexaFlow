import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import usePendingOwnershipTransfer from "../usePendingOwnershipTransfer";

import {
  workspaceOwnershipTransferService as service,
} from "../../../services/workspaceOwnershipTransferService";

vi.mock("../../../services/workspaceOwnershipTransferService", () => ({
  workspaceOwnershipTransferService: {
    getPending: vi.fn(),
  },
}));

const transfer = {
  id: "transfer",
  workspaceId: "workspace",
  workspaceName: "Example",
  requestedByUserId: "owner",
  recipientUserId: "recipient",
  createdAt: "2026-12-01T10:00:00Z",
  expiresAt: "2026-12-02T10:00:00Z",
  isExpired: false,
};

describe("pending ownership transfer hook", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it.each(["owner", "recipient"])(
    "loads an accessible transfer for %s",
    async (userId) => {
      vi.mocked(service.getPending).mockResolvedValue(transfer);

      const { result } = renderHook(() =>
        usePendingOwnershipTransfer("workspace", userId),
      );

      await waitFor(() => expect(result.current.ready).toBe(true));

      expect(result.current.transfer).toEqual(transfer);
    },
  );

  it("handles the absence of a pending transfer", async () => {
    vi.mocked(service.getPending).mockResolvedValue(null);

    const { result } = renderHook(() =>
      usePendingOwnershipTransfer("workspace", "owner"),
    );

    await waitFor(() => expect(result.current.ready).toBe(true));

    expect(result.current.transfer).toBeNull();
  });

  it("rejects a transfer belonging to another workspace", async () => {
    vi.mocked(service.getPending).mockResolvedValue({
      ...transfer,
      workspaceId: "different-workspace",
    });

    const { result } = renderHook(() =>
      usePendingOwnershipTransfer("workspace", "owner"),
    );

    await waitFor(() => expect(result.current.error).toBe(true));

    expect(result.current.transfer).toBeNull();
  });

  it("rejects a transfer belonging to unrelated accounts", async () => {
    vi.mocked(service.getPending).mockResolvedValue(transfer);

    const { result } = renderHook(() =>
      usePendingOwnershipTransfer("workspace", "outsider"),
    );

    await waitFor(() => expect(result.current.error).toBe(true));

    expect(result.current.transfer).toBeNull();
  });

  it("handles request failures safely", async () => {
    vi.mocked(service.getPending).mockRejectedValue(
      new Error("Network failure"),
    );

    const { result } = renderHook(() =>
      usePendingOwnershipTransfer("workspace", "owner"),
    );

    await waitFor(() => expect(result.current.error).toBe(true));

    expect(result.current.transfer).toBeNull();
  });
});
