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

const transfer = {
  id: "22222222-2222-4222-8222-222222222222",
  workspaceId,
  workspaceName: "Example workspace",
  requestedByUserId: "owner",
  recipientUserId: "recipient",
  createdAt: "2026-12-01T10:00:00Z",
  expiresAt: "2026-12-02T10:00:00Z",
  isExpired: false,
};

describe("ownership transfer read service", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("loads the pending transfer", async () => {
    vi.mocked(api.get).mockResolvedValue({ data: transfer });

    await expect(
      service.getPending(workspaceId),
    ).resolves.toEqual(transfer);

    expect(api.get).toHaveBeenCalledExactlyOnceWith(
      `/workspaces/${workspaceId}/ownership-transfers/pending`,
      { signal: undefined },
    );
  });

  it("supports aborting obsolete requests", async () => {
    const controller = new AbortController();

    vi.mocked(api.get).mockResolvedValue({ data: transfer });

    await service.getPending(workspaceId, controller.signal);

    expect(api.get).toHaveBeenCalledExactlyOnceWith(
      `/workspaces/${workspaceId}/ownership-transfers/pending`,
      { signal: controller.signal },
    );
  });

  it("treats an unavailable transfer as null", async () => {
    vi.mocked(api.get).mockRejectedValue({
      isAxiosError: true,
      response: { status: 404 },
    });

    await expect(
      service.getPending(workspaceId),
    ).resolves.toBeNull();
  });

  it.each([400, 401, 403, 409, 429, 500])(
    "propagates HTTP %s instead of hiding the failure",
    async (status) => {
      const error = {
        isAxiosError: true,
        response: { status },
      };

      vi.mocked(api.get).mockRejectedValue(error);

      await expect(
        service.getPending(workspaceId),
      ).rejects.toBe(error);
    },
  );
});
