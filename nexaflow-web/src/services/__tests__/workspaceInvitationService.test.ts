import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { workspaceInvitationService } from "../workspaceInvitationService";

vi.mock("../api", () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
    delete: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";
const invitationId = "22222222-2222-4222-8222-222222222222";
const token = "A".repeat(43);

const invitation = {
  id: invitationId,
  recipientEmail: "member@example.com",
  createdAt: "2026-11-30T10:00:00Z",
  expiresAt: "2026-12-01T10:00:00Z",
  status: "Pending",
};

describe("workspaceInvitationService", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("requests an invitation without assigning a role", async () => {
    vi.mocked(api.post).mockResolvedValue({ data: {} });

    await workspaceInvitationService.issue(
      workspaceId,
      "  member@example.com  ",
    );

    expect(api.post).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/invitations`,
      { email: "member@example.com" },
    );
  });

  it("loads workspace invitations", async () => {
    vi.mocked(api.get).mockResolvedValue({
      data: [invitation],
    });

    await expect(
      workspaceInvitationService.getAll(workspaceId),
    ).resolves.toEqual([invitation]);

    expect(api.get).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/invitations`,
    );
  });

  it("revokes an invitation", async () => {
    vi.mocked(api.delete).mockResolvedValue({});

    await workspaceInvitationService.revoke(
      workspaceId,
      invitationId,
    );

    expect(api.delete).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/invitations/${invitationId}`,
    );
  });

  it("previews an invitation with the token only in the body", async () => {
    const preview = {
      invitationId,
      workspaceName: "Example workspace",
      expiresAt: invitation.expiresAt,
      alreadyMember: false,
    };

    vi.mocked(api.post).mockResolvedValue({ data: preview });

    await expect(
      workspaceInvitationService.preview(invitationId, token),
    ).resolves.toEqual(preview);

    expect(api.post).toHaveBeenCalledWith(
      `/workspace-invitations/${invitationId}/preview`,
      { token },
    );
  });

  it.each([true, false])(
    "submits an explicit recipient decision: %s",
    async (accept) => {
      const result = {
        status: accept ? "Accepted" : "Declined",
      };

      vi.mocked(api.post).mockResolvedValue({ data: result });

      await expect(
        workspaceInvitationService.respond(
          invitationId, token, accept,
        ),
      ).resolves.toEqual(result);

      expect(api.post).toHaveBeenCalledWith(
        `/workspace-invitations/${invitationId}/respond`,
        { token, accept },
      );
    },
  );

  it("encodes identifiers used in request paths", async () => {
    vi.mocked(api.delete).mockResolvedValue({});

    await workspaceInvitationService.revoke("a/b", "c/d");

    expect(api.delete).toHaveBeenCalledWith(
      "/workspaces/a%2Fb/invitations/c%2Fd",
    );
  });

  it("propagates issuance failures without retrying", async () => {
    const error = new Error("Forbidden");

    vi.mocked(api.post).mockRejectedValue(error);

    await expect(
      workspaceInvitationService.issue(
        workspaceId, "member@example.com",
      ),
    ).rejects.toBe(error);

    expect(api.post).toHaveBeenCalledOnce();
  });

  it("does not retry recipient decisions", async () => {
    const error = new Error("Conflict");

    vi.mocked(api.post).mockRejectedValue(error);

    await expect(
      workspaceInvitationService.respond(
        invitationId, token, true,
      ),
    ).rejects.toBe(error);

    expect(api.post).toHaveBeenCalledOnce();
  });

  it("requests additional pages with bounded query parameters", async () => {
    vi.mocked(api.get).mockResolvedValue({
      data: [invitation],
    });

    await expect(
      workspaceInvitationService.getAll(workspaceId, 100),
    ).resolves.toEqual([invitation]);

    expect(api.get).toHaveBeenCalledExactlyOnceWith(
      `/workspaces/${workspaceId}/invitations`,
      {
        params: { limit: 100, offset: 100 },
      },
    );
  });

  it.each([-1, 100001, 1.5, NaN, Infinity])(
    "rejects an invalid pagination offset: %s",
    async (offset) => {
      await expect(
        workspaceInvitationService.getAll(workspaceId, offset),
      ).rejects.toThrow("Invalid invitation page offset.");

      expect(api.get).not.toHaveBeenCalled();
    },
  );

  it("encodes workspace identifiers in paginated requests", async () => {
    vi.mocked(api.get).mockResolvedValue({ data: [] });

    await workspaceInvitationService.getAll("a/b", 100);

    expect(api.get).toHaveBeenCalledExactlyOnceWith(
      "/workspaces/a%2Fb/invitations",
      { params: { limit: 100, offset: 100 } },
    );
  });
});
