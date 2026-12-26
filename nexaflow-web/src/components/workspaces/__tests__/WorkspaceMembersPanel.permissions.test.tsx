import { workspaceInvitationService } from "../../../services/workspaceInvitationService";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";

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
  admin,
  member,
  owner,
  workspaceA,
} from "./workspaceMembersTestUtils";

describe("WorkspaceMembersPanel - permissions", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(workspaceInvitationService.getAll).mockResolvedValue([]);
  });

it("shows invitation controls to Owners", async () => {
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
      screen.getByRole("textbox", { name: /Recipient email/i }),
    ).toBeInTheDocument();

    expect(screen.getByRole("button", { name: "Send Invitation" })).toBeDisabled();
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
      screen.queryByRole("button", { name: "Send Invitation" }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole("textbox", { name: /Recipient email/i }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Remove" }),
    ).not.toBeInTheDocument();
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


vi.mock("../../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    getAll: vi.fn().mockResolvedValue([]),
    issue: vi.fn(),
    revoke: vi.fn(),
  },
}));
