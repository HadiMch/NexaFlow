import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMembersPanel from "../WorkspaceMembersPanel";
import { workspaceService } from "../../../services/workspaceService";
import { member, owner, admin, workspaceA } from "./workspaceMembersTestUtils";

vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    getMembers: vi.fn(),
    addMember: vi.fn(),
    addMemberByEmail: vi.fn(),
    updateMemberRole: vi.fn(),
    removeMember: vi.fn(),
  },
}));

describe("WorkspaceMembersPanel - email addition", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(workspaceService.getMembers).mockResolvedValue([member]);
  });

  it("shows email addition controls to Owners", async () => {
    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    expect(
      screen.getByRole("textbox", { name: /Member email/i }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Add by Email" }),
    ).toBeDisabled();
  });

  it("does not expose email addition controls to Admins", async () => {
    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={admin.userId}
        isOwner={false}
      />,
    );

    await screen.findByText(member.email);

    expect(
      screen.queryByRole("textbox", { name: /Member email/i }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Add by Email" }),
    ).not.toBeInTheDocument();

    expect(workspaceService.addMemberByEmail).not.toHaveBeenCalled();
  });

  it("refreshes the member list after email addition", async () => {
    const user = userEvent.setup();

    const newMember = {
      ...member,
      userId: "email-added-member",
      email: "new.member@example.com",
    };

    vi.mocked(workspaceService.getMembers)
      .mockResolvedValueOnce([member])
      .mockResolvedValueOnce([member, newMember]);

    vi.mocked(workspaceService.addMemberByEmail)
      .mockResolvedValue(newMember);

    render(
      <WorkspaceMembersPanel
        workspaceId={workspaceA}
        currentUserId={owner.userId}
        isOwner={true}
      />,
    );

    await screen.findByText(member.email);

    await user.type(
      screen.getByRole("textbox", { name: /Member email/i }),
      newMember.email,
    );

    await user.click(
      screen.getByRole("button", { name: "Add by Email" }),
    );

    expect(await screen.findByText(newMember.email))
      .toBeInTheDocument();

    expect(workspaceService.addMemberByEmail)
      .toHaveBeenCalledWith(workspaceA, newMember.email);

    expect(workspaceService.getMembers).toHaveBeenCalledTimes(2);
    expect(workspaceService.addMember).not.toHaveBeenCalled();
  });
});
