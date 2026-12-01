import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMembersPanel from "../WorkspaceMembersPanel";

import { workspaceService } from "../../../services/workspaceService";

import {
  workspaceInvitationService,
} from "../../../services/workspaceInvitationService";

import {
  member,
  owner,
  admin,
  workspaceA,
} from "./workspaceMembersTestUtils";

vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    getMembers: vi.fn(),
    updateMemberRole: vi.fn(),
    removeMember: vi.fn(),
  },
}));

vi.mock("../../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    getAll: vi.fn(),
    issue: vi.fn(),
    revoke: vi.fn(),
  },
}));

describe("WorkspaceMembersPanel - invitations", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(workspaceService.getMembers)
      .mockResolvedValue([member]);

    vi.mocked(workspaceInvitationService.getAll)
      .mockResolvedValue([]);

    vi.mocked(workspaceInvitationService.issue)
      .mockResolvedValue(undefined);
  });

  it("shows invitation management to Owners", async () => {
    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    expect(screen.getByRole("region", {
      name: "Invitation management",
    })).toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Send Invitation",
    })).toBeDisabled();
  });

  it("does not expose invitation management to Admins", async () => {
    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={admin.userId}
        isOwner={false}
      />,
    );

    await screen.findByText(member.email);

    expect(screen.queryByRole("region", {
      name: "Invitation management",
    })).not.toBeInTheDocument();

    expect(workspaceInvitationService.getAll)
      .not.toHaveBeenCalled();
  });

  it("requests consent without immediately adding membership", async () => {
    const user = userEvent.setup();

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);
    await screen.findByText("No invitations have been recorded.");

    await user.type(
      screen.getByRole("textbox", {
        name: /Recipient email/i,
      }),
      "new.member@example.com",
    );

    await user.click(screen.getByRole("button", {
      name: "Send Invitation",
    }));

    await waitFor(() => {
      expect(workspaceInvitationService.getAll)
        .toHaveBeenCalledTimes(2);
    });

    expect(workspaceInvitationService.issue)
      .toHaveBeenCalledExactlyOnceWith(
        workspaceA,
        "new.member@example.com",
      );

    expect(workspaceService.getMembers)
      .toHaveBeenCalledOnce();

    expect(screen.queryByText("new.member@example.com"))
      .not.toBeInTheDocument();
  });

  it("does not expose either legacy direct-add control", async () => {
    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    expect(screen.queryByRole("textbox", {
      name: /User ID/i,
    })).not.toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: "Add by Email",
    })).not.toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: "Add Member",
    })).not.toBeInTheDocument();
  });
});
