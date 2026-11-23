import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMembersPanel from "../WorkspaceMembersPanel";
import { workspaceService } from "../../../services/workspaceService";
import type { WorkspaceMember } from "../../../services/workspaceService";

vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    getMembers: vi.fn(),
    addMember: vi.fn(),
  },
}));

const workspaceA = "11111111-1111-4111-8111-111111111111";
const workspaceB = "22222222-2222-4222-8222-222222222222";

const member: WorkspaceMember = {
  userId: "member-123",
  email: "member@example.com",
  role: "Member",
  joinedAt: "2026-11-23T10:00:00Z",
};

describe("WorkspaceMembersPanel", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("loads and displays workspace members", async () => {
    vi.mocked(workspaceService.getMembers)
      .mockResolvedValue([member]);

    render(<WorkspaceMembersPanel workspaceId={workspaceA} currentUserId="admin-user" isOwner={false} />);

    expect(
      await screen.findByText(member.email),
    ).toBeInTheDocument();

    expect(screen.getByText("Member")).toBeInTheDocument();

    expect(workspaceService.getMembers)
      .toHaveBeenCalledWith(workspaceA);
  });

  it("displays an empty state", async () => {
    vi.mocked(workspaceService.getMembers)
      .mockResolvedValue([]);

    render(<WorkspaceMembersPanel workspaceId={workspaceA} currentUserId="admin-user" isOwner={false} />);

    expect(
      await screen.findByText(
        "No members were returned for this workspace.",
      ),
    ).toBeInTheDocument();
  });

  it("allows retry after a failed request", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.getMembers)
      .mockRejectedValueOnce(new Error("Network unavailable"))
      .mockResolvedValueOnce([member]);

    render(<WorkspaceMembersPanel workspaceId={workspaceA} currentUserId="admin-user" isOwner={false} />);

    expect(
      await screen.findByRole("alert"),
    ).toHaveTextContent("Unable to load workspace members.");

    await user.click(
      screen.getByRole("button", { name: "Refresh members" }),
    );

    expect(
      await screen.findByText(member.email),
    ).toBeInTheDocument();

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
      <WorkspaceMembersPanel workspaceId={workspaceA} currentUserId="admin-user" isOwner={false} />,
    );

    rerender(<WorkspaceMembersPanel workspaceId={workspaceB} currentUserId="admin-user" isOwner={false} />);

    expect(
      await screen.findByText(newMember.email),
    ).toBeInTheDocument();

    resolveOld([member]);

    await waitFor(() => {
      expect(screen.getByText(newMember.email)).toBeInTheDocument();
      expect(screen.queryByText(member.email)).not.toBeInTheDocument();
    });

    expect(workspaceService.getMembers).toHaveBeenCalledWith(workspaceA);
    expect(workspaceService.getMembers).toHaveBeenCalledWith(workspaceB);
  });

  it("shows Add Member controls to Owners", async () => {
    vi.mocked(workspaceService.getMembers)
      .mockResolvedValue([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="owner-123"
        isOwner={true}
      />,
    );

    expect(
      await screen.findByText(member.email),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("textbox", { name: /User ID/i }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Add Member" }),
    ).toBeDisabled();
  });

  it("keeps member listing read-only for Admins", async () => {
    vi.mocked(workspaceService.getMembers)
      .mockResolvedValue([member]);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId="admin-123"
        isOwner={false}
      />,
    );

    expect(
      await screen.findByText(member.email),
    ).toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Add Member" }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole("textbox", { name: /User ID/i }),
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

    vi.mocked(workspaceService.addMember)
      .mockResolvedValue(newMember);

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

    await user.click(
      screen.getByRole("button", { name: "Add Member" }),
    );

    expect(
      await screen.findByText(newMember.email),
    ).toBeInTheDocument();

    expect(workspaceService.addMember).toHaveBeenCalledWith(
      workspaceA,
      newMember.userId,
    );

    expect(workspaceService.getMembers).toHaveBeenCalledTimes(2);
  });
});
