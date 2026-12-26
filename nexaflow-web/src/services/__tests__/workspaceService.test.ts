import { beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError } from "axios";

import api from "../api";
import { workspaceService } from "../workspaceService";

vi.mock("../api", () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
    patch: vi.fn(),
    delete: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";
const userId = "test-user-123";

const workspace = {
  id: workspaceId,
  name: "Engineering",
  role: "Owner" as const,
  createdAt: "2026-11-23T10:00:00Z",
};

const member = {
  userId,
  email: "member@example.com",
  role: "Member" as const,
  joinedAt: "2026-11-23T10:30:00Z",
};

describe("workspaceService", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("retrieves authenticated user's workspaces", async () => {
    vi.mocked(api.get).mockResolvedValueOnce({
      data: [workspace],
    });

    await expect(workspaceService.getAll()).resolves.toEqual([
      workspace,
    ]);

    expect(api.get).toHaveBeenCalledWith("/workspaces");
  });

  it("creates a workspace with a trimmed name", async () => {
    vi.mocked(api.post).mockResolvedValueOnce({
      data: workspace,
    });

    await expect(
      workspaceService.create("  Engineering  "),
    ).resolves.toEqual(workspace);

    expect(api.post).toHaveBeenCalledWith(
      "/workspaces",
      { name: "Engineering" },
    );
  });

  it("renames a workspace using its explicit ID", async () => {
    vi.mocked(api.patch).mockResolvedValueOnce({
      data: workspace,
    });

    await workspaceService.rename(
      workspaceId,
      "  Engineering  ",
    );

    expect(api.patch).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}`,
      { name: "Engineering" },
    );
  });

  it("retrieves members of the requested workspace", async () => {
    vi.mocked(api.get).mockResolvedValueOnce({
      data: [member],
    });

    await expect(
      workspaceService.getMembers(workspaceId),
    ).resolves.toEqual([member]);

    expect(api.get).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/members`,
    );
  });


  it("updates a member role through its own endpoint", async () => {
    vi.mocked(api.patch).mockResolvedValueOnce({
      data: { ...member, role: "Admin" },
    });

    await workspaceService.updateMemberRole(
      workspaceId,
      userId,
      "Admin",
    );

    expect(api.patch).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/members/${userId}/role`,
      { role: "Admin" },
    );
  });

  it("removes a member using DELETE", async () => {
    vi.mocked(api.delete).mockResolvedValueOnce({
      status: 204,
    });

    await workspaceService.removeMember(
      workspaceId,
      userId,
    );

    expect(api.delete).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/members/${userId}`,
    );

    expect(api.delete).toHaveBeenCalledTimes(1);
  });

  it("safely encodes user IDs in member URLs", async () => {
    vi.mocked(api.delete).mockResolvedValueOnce({
      status: 204,
    });

    await workspaceService.removeMember(
      workspaceId,
      "user/other@example.com",
    );

    expect(api.delete).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/members/user%2Fother%40example.com`,
    );
  });

  it("propagates forbidden errors without retrying", async () => {
    const forbidden = new AxiosError(
      "Forbidden",
      "ERR_BAD_RESPONSE",
      undefined,
      undefined,
      {
        data: {},
        status: 403,
        statusText: "Forbidden",
        headers: {},
        config: { headers: {} } as never,
      },
    );

    vi.mocked(api.patch).mockRejectedValueOnce(forbidden);

    await expect(
      workspaceService.rename(workspaceId, "Restricted"),
    ).rejects.toBe(forbidden);

    expect(api.patch).toHaveBeenCalledTimes(1);
  });

  it("requests workspace deletion using DELETE", async () => {
    const result = {
      workspaceId,
      deletionRequestedAt: "2026-12-05T10:00:00Z",
      purgeEligibleAt: "2027-01-04T10:00:00Z",
    };

    vi.mocked(api.delete).mockResolvedValueOnce({ data: result });

    await expect(
      workspaceService.requestDeletion(workspaceId),
    ).resolves.toEqual(result);

    expect(api.delete).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}`,
    );
  });

  it("restores a workspace using its explicit ID", async () => {
    vi.mocked(api.post).mockResolvedValueOnce({
      data: { workspaceId },
    });

    await workspaceService.restore(workspaceId);

    expect(api.post).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/restore`,
    );
  });
});