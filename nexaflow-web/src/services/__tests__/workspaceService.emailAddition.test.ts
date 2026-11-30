import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { workspaceService } from "../workspaceService";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

describe("workspace email addition service", () => {
  const workspaceId = "11111111-1111-4111-8111-111111111111";

  const member = {
    userId: "new-member",
    email: "member@example.com",
    role: "Member",
    joinedAt: "2026-11-30T10:00:00Z",
  };

  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("adds a member through the email endpoint", async () => {
    vi.mocked(api.post).mockResolvedValue({ data: member });

    await expect(
      workspaceService.addMemberByEmail(
        workspaceId,
        "member@example.com",
      ),
    ).resolves.toEqual(member);

    expect(api.post).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/members/by-email`,
      { email: "member@example.com" },
    );
  });

  it("trims email without assigning a privileged role", async () => {
    vi.mocked(api.post).mockResolvedValue({ data: member });

    await workspaceService.addMemberByEmail(
      workspaceId,
      "  MEMBER@example.com  ",
    );

    expect(api.post).toHaveBeenCalledWith(
      `/workspaces/${workspaceId}/members/by-email`,
      { email: "MEMBER@example.com" },
    );
  });

  it("propagates failures without retrying", async () => {
    const error = new Error("Forbidden");

    vi.mocked(api.post).mockRejectedValue(error);

    await expect(
      workspaceService.addMemberByEmail(
        workspaceId,
        "member@example.com",
      ),
    ).rejects.toBe(error);

    expect(api.post).toHaveBeenCalledOnce();
  });
});
