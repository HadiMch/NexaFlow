import { workspaceInvitationService } from "../../../services/workspaceInvitationService";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMembersPanel from "../WorkspaceMembersPanel";
import { workspaceService } from "../../../services/workspaceService";
import type { WorkspaceMember } from "../../../services/workspaceService";
vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    getMembers: vi.fn(),
    updateMemberRole: vi.fn(),
    removeMember: vi.fn(),
  },
}));
import {
  member,
  workspaceA,
  workspaceB,
} from "./workspaceMembersTestUtils";

describe("WorkspaceMembersPanel - loading", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(workspaceInvitationService.getAll).mockResolvedValue([]);
  });

it("loads and displays workspace members", async () => {
    vi.mocked(workspaceService.getMembers).mockResolvedValue([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="admin-user"
        isOwner={false}
      />,
    );

    expect(await screen.findByText(member.email)).toBeInTheDocument();

    expect(screen.getByText("Member")).toBeInTheDocument();

    expect(workspaceService.getMembers).toHaveBeenCalledWith(workspaceA);
  });

it("displays an empty state", async () => {
    vi.mocked(workspaceService.getMembers).mockResolvedValue([]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="admin-user"
        isOwner={false}
      />,
    );

    expect(
      await screen.findByText("No members were returned for this workspace."),
    ).toBeInTheDocument();
  });

it("allows retry after a failed request", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.getMembers)
      .mockRejectedValueOnce(new Error("Network unavailable"))
      .mockResolvedValueOnce([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="admin-user"
        isOwner={false}
      />,
    );

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to load workspace members.",
    );

    await user.click(
      screen.getByRole("button", {
        name: "Refresh members",
      }),
    );

    expect(await screen.findByText(member.email)).toBeInTheDocument();

    expect(workspaceService.getMembers).toHaveBeenCalledTimes(2);
  });

it("ignores an outdated response after workspace change", async () => {
    let resolveOld!: (members: WorkspaceMember[]) => void;

    const oldRequest = new Promise<WorkspaceMember[]>((resolve) => {
      resolveOld = resolve;
    });

    const newMember: WorkspaceMember = {
      ...member,
      userId: "other-user",
      email: "new-workspace@example.com",
    };

    vi.mocked(workspaceService.getMembers)
      .mockReturnValueOnce(oldRequest)
      .mockResolvedValueOnce([newMember]);

    const { rerender } = render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="admin-user"
        isOwner={false}
      />,
    );

    rerender(
      <WorkspaceMembersPanel
        workspaceId={workspaceB}
        currentUserId="admin-user"
        isOwner={false}
      />,
    );

    expect(await screen.findByText(newMember.email)).toBeInTheDocument();

    resolveOld([member]);

    await waitFor(() => {
      expect(screen.getByText(newMember.email)).toBeInTheDocument();
      expect(screen.queryByText(member.email)).not.toBeInTheDocument();
    });

    expect(workspaceService.getMembers).toHaveBeenCalledWith(workspaceA);
    expect(workspaceService.getMembers).toHaveBeenCalledWith(workspaceB);
  });
});


vi.mock("../../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    getAll: vi.fn().mockResolvedValue([]),
    issue: vi.fn(),
    revoke: vi.fn(),
  },
}));
