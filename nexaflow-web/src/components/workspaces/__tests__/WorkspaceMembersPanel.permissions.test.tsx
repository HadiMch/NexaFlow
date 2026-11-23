import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMembersPanel from "../WorkspaceMembersPanel";
import { workspaceService } from "../../../services/workspaceService";
import type { WorkspaceMember } from "../../../services/workspaceService";
vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    getMembers: vi.fn(),
    addMember: vi.fn(),
    updateMemberRole: vi.fn(),
    removeMember: vi.fn(),
  },
}));
import {
  admin,
  member,
  owner,
  workspaceA,
} from "./workspaceMembersTestUtils";

describe("WorkspaceMembersPanel - permissions", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

it("shows Add Member controls to Owners", async () => {
    vi.mocked(workspaceService.getMembers).mockResolvedValue([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="owner-123"
        isOwner={true}
      />,
    );

    expect(await screen.findByText(member.email)).toBeInTheDocument();

    expect(
      screen.getByRole("textbox", { name: /User ID/i }),
    ).toBeInTheDocument();

    expect(screen.getByRole("button", { name: "Add Member" })).toBeDisabled();
  });

it("keeps member listing read-only for Admins", async () => {
    vi.mocked(workspaceService.getMembers).mockResolvedValue([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="admin-123"
        isOwner={false}
      />,
    );

    expect(await screen.findByText(member.email)).toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Add Member" }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole("textbox", { name: /User ID/i }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Remove" }),
    ).not.toBeInTheDocument();
  });

it("refreshes the member list after an Owner adds a user", async () => {
    const user = userEvent.setup();

    const newMember: WorkspaceMember = {
      ...member,
      userId: "new-member-456",
      email: "new.member@example.com",
    };

    vi.mocked(workspaceService.getMembers)
      .mockResolvedValueOnce([member])
      .mockResolvedValueOnce([member, newMember]);

    vi.mocked(workspaceService.addMember).mockResolvedValue(newMember);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="owner-123"
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    await user.type(
      screen.getByRole("textbox", { name: /User ID/i }),
      newMember.userId,
    );

    await user.click(screen.getByRole("button", { name: "Add Member" }));

    expect(await screen.findByText(newMember.email)).toBeInTheDocument();

    expect(workspaceService.addMember).toHaveBeenCalledWith(
      workspaceA,
      newMember.userId,
    );

    expect(workspaceService.getMembers).toHaveBeenCalledTimes(2);
  });

it("allows Owners to remove ordinary Members", async () => {
    vi.mocked(workspaceService.getMembers).mockResolvedValue([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    expect(screen.getByRole("button", { name: "Remove" })).toBeInTheDocument();
  });

it("allows Owners to remove Admins", async () => {
    vi.mocked(workspaceService.getMembers).mockResolvedValue([admin]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(admin.email);

    expect(screen.getByRole("button", { name: "Remove" })).toBeInTheDocument();
  });

it("does not allow Owners to remove themselves or another Owner", async () => {
    vi.mocked(workspaceService.getMembers).mockResolvedValue([
      owner,
      {
        ...owner,
        userId: "another-owner",
        email: "another-owner@example.com",
      },
    ]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    expect(await screen.findByText(owner.email)).toBeInTheDocument();

    expect(screen.getByText("another-owner@example.com")).toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Remove" }),
    ).not.toBeInTheDocument();
  });
});
