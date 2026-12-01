import { workspaceInvitationService } from "../../../services/workspaceInvitationService";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMembersPanel from "../WorkspaceMembersPanel";
import { workspaceService } from "../../../services/workspaceService";
vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    getMembers: vi.fn(),
    updateMemberRole: vi.fn(),
    removeMember: vi.fn(),
  },
}));
import {
  member,
  owner,
  workspaceA,
} from "./workspaceMembersTestUtils";

describe("WorkspaceMembersPanel - removal", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(workspaceInvitationService.getAll).mockResolvedValue([]);
  });

it("does not remove a member when confirmation is cancelled", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.getMembers).mockResolvedValue([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    await user.click(screen.getByRole("button", { name: "Remove" }));

    expect(
      screen.getByRole("dialog", {
        name: "Remove Workspace Member",
      }),
    ).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Cancel" }));

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();

    expect(workspaceService.removeMember).not.toHaveBeenCalled();
  });

it("removes a member and refreshes the list after confirmation", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.getMembers)
      .mockResolvedValueOnce([member])
      .mockResolvedValueOnce([]);

    vi.mocked(workspaceService.removeMember).mockResolvedValue(undefined);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    await user.click(screen.getByRole("button", { name: "Remove" }));

    await user.click(
      screen.getByRole("button", {
        name: "Remove Member",
      }),
    );

    await waitFor(() => {
      expect(workspaceService.removeMember).toHaveBeenCalledWith(
        workspaceA,
        member.userId,
      );
    });

    expect(
      await screen.findByText("No members were returned for this workspace."),
    ).toBeInTheDocument();

    expect(workspaceService.getMembers).toHaveBeenCalledTimes(2);
  });

it("displays an error when member removal fails", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.getMembers).mockResolvedValue([member]);

    vi.mocked(workspaceService.removeMember).mockRejectedValue(
      new Error("Forbidden"),
    );

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    await user.click(screen.getByRole("button", { name: "Remove" }));

    await user.click(
      screen.getByRole("button", {
        name: "Remove Member",
      }),
    );

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to remove this member. Check your permissions and try again.",
    );

    expect(workspaceService.removeMember).toHaveBeenCalledTimes(1);

    expect(workspaceService.getMembers).toHaveBeenCalledTimes(1);
  });
});


vi.mock("../../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    getAll: vi.fn().mockResolvedValue([]),
    issue: vi.fn(),
    revoke: vi.fn(),
  },
}));
