import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { workspaceOwnershipTransferService as service } from "../workspaceOwnershipTransferService";

vi.mock("../api", () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";
const transferId = "22222222-2222-4222-8222-222222222222";
const recipientId = "recipient-account";
const password = " ExamplePassword!123 ";

describe("workspace ownership transfer service", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("issues a transfer without modifying the password", async () => {
    const result = {
      id: transferId,
      expiresAt: "2026-12-02T10:00:00Z",
    };

    vi.mocked(api.post).mockResolvedValue({ data: result });

    await expect(
      service.issue(workspaceId, recipientId, password),
    ).resolves.toEqual(result);

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      `/workspaces/${workspaceId}/ownership-transfers`,
      { recipientUserId: recipientId, password },
    );
  });

  it("accepts using explicit password confirmation", async () => {
    vi.mocked(api.post).mockResolvedValue({});

    await service.accept(transferId, password);

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      `/workspace-ownership-transfers/${transferId}/accept`,
      { password },
    );
  });

  it("declines without sending a password", async () => {
    vi.mocked(api.post).mockResolvedValue({});

    await service.decline(transferId);

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      `/workspace-ownership-transfers/${transferId}/decline`,
    );
  });

  it("cancels through the workspace-specific endpoint", async () => {
    vi.mocked(api.post).mockResolvedValue({});

    await service.cancel(workspaceId, transferId);

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      `/workspaces/${workspaceId}/ownership-transfers/${transferId}/cancel`,
    );
  });

  it("encodes workspace and transfer identifiers", async () => {
    vi.mocked(api.post).mockResolvedValue({});

    await service.cancel("a/b", "c/d");

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      "/workspaces/a%2Fb/ownership-transfers/c%2Fd/cancel",
    );
  });
});
