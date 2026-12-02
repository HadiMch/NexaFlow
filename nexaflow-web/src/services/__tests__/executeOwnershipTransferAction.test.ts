import { beforeEach, describe, expect, it, vi } from "vitest";

import {
  executeOwnershipTransferAction,
} from "../executeOwnershipTransferAction";

import {
  workspaceOwnershipTransferService as service,
} from "../workspaceOwnershipTransferService";

vi.mock("../workspaceOwnershipTransferService", () => ({
  workspaceOwnershipTransferService: {
    issue: vi.fn(),
    accept: vi.fn(),
    decline: vi.fn(),
    cancel: vi.fn(),
  },
}));

describe("ownership transfer action dispatcher", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("dispatches issuance with the exact password", async () => {
    await executeOwnershipTransferAction("workspace", {
      type: "issue",
      recipientUserId: "recipient",
      password: " password ",
    });

    expect(service.issue).toHaveBeenCalledExactlyOnceWith(
      "workspace", "recipient", " password ",
    );
  });

  it("dispatches acceptance", async () => {
    await executeOwnershipTransferAction("workspace", {
      type: "accept",
      transferId: "transfer",
      password: "password",
    });

    expect(service.accept).toHaveBeenCalledExactlyOnceWith(
      "transfer", "password",
    );
  });

  it("dispatches decline without a password", async () => {
    await executeOwnershipTransferAction("workspace", {
      type: "decline",
      transferId: "transfer",
    });

    expect(service.decline).toHaveBeenCalledExactlyOnceWith(
      "transfer",
    );
  });

  it("dispatches workspace-specific cancellation", async () => {
    await executeOwnershipTransferAction("workspace", {
      type: "cancel",
      transferId: "transfer",
    });

    expect(service.cancel).toHaveBeenCalledExactlyOnceWith(
      "workspace", "transfer",
    );
  });

  it("propagates failures without retrying", async () => {
    const error = new Error("Request failed");

    vi.mocked(service.accept).mockRejectedValue(error);

    await expect(
      executeOwnershipTransferAction("workspace", {
        type: "accept",
        transferId: "transfer",
        password: "password",
      }),
    ).rejects.toBe(error);

    expect(service.accept).toHaveBeenCalledOnce();
  });
});
