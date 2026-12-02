import { beforeEach, describe, expect, it, vi } from "vitest";

import { executeOwnershipTransferAction } from
  "../executeOwnershipTransferAction";

import { workspaceOwnershipTransferService as service } from
  "../workspaceOwnershipTransferService";

import { broadcastOwnershipChange } from
  "../workspaceOwnershipBroadcast";

vi.mock("../workspaceOwnershipTransferService", () => ({
  workspaceOwnershipTransferService: {
    issue: vi.fn(),
    accept: vi.fn(),
    decline: vi.fn(),
    cancel: vi.fn(),
  },
}));

vi.mock("../workspaceOwnershipBroadcast", () => ({
  broadcastOwnershipChange: vi.fn(),
}));

describe("ownership change broadcasts", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("broadcasts confirmed acceptance", async () => {
    await executeOwnershipTransferAction("workspace", {
      type: "accept",
      transferId: "transfer",
      password: "password",
    });

    expect(broadcastOwnershipChange)
      .toHaveBeenCalledExactlyOnceWith();
  });

  it("does not broadcast rejected acceptance", async () => {
    vi.mocked(service.accept)
      .mockRejectedValue(new Error("Rejected"));

    await expect(
      executeOwnershipTransferAction("workspace", {
        type: "accept",
        transferId: "transfer",
        password: "password",
      }),
    ).rejects.toThrow();

    expect(broadcastOwnershipChange).not.toHaveBeenCalled();
  });

  it.each(["decline", "cancel"] as const)(
    "does not broadcast %s as a role change",
    async (type) => {
      await executeOwnershipTransferAction("workspace", {
        type,
        transferId: "transfer",
      });

      expect(broadcastOwnershipChange).not.toHaveBeenCalled();
    },
  );

  it("does not broadcast issuance as a role change", async () => {
    await executeOwnershipTransferAction("workspace", {
      type: "issue",
      recipientUserId: "recipient",
      password: "password",
    });

    expect(broadcastOwnershipChange).not.toHaveBeenCalled();
  });
});
