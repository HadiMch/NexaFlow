import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMemberRoleEditor from "../WorkspaceMemberRoleEditor";
import { workspaceService } from "../../../services/workspaceService";

vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    updateMemberRole: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";

const member = {
  userId: "member-123",
  email: "member@example.com",
  role: "Member" as const,
  joinedAt: "2026-11-23T10:00:00Z",
};

describe("WorkspaceMemberRoleEditor", () => {
  const onUpdated = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("promotes a Member to Admin", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.updateMemberRole)
      .mockResolvedValue({ ...member, role: "Admin" });

    render(
      <WorkspaceMemberRoleEditor
        workspaceId={workspaceId}
        member={member}
        currentUserId="owner-456"
        onUpdated={onUpdated}
      />,
    );

    await user.selectOptions(
      screen.getByRole("combobox", {
        name: "Role for member@example.com",
      }),
      "Admin",
    );

    await user.click(
      screen.getByRole("button", { name: "Update role" }),
    );

    await waitFor(() => {
      expect(workspaceService.updateMemberRole)
        .toHaveBeenCalledWith(workspaceId, member.userId, "Admin");
    });

    await waitFor(() => {
      expect(onUpdated).toHaveBeenCalledOnce();
    });
  });

  it("prevents updating the current user's role", () => {
    const { container } = render(
      <WorkspaceMemberRoleEditor
        workspaceId={workspaceId}
        member={member}
        currentUserId={member.userId}
        onUpdated={onUpdated}
      />,
    );

    expect(container).toBeEmptyDOMElement();
    expect(workspaceService.updateMemberRole).not.toHaveBeenCalled();
  });

  it("prevents changing another Owner's role", () => {
    const { container } = render(
      <WorkspaceMemberRoleEditor
        workspaceId={workspaceId}
        member={{ ...member, role: "Owner" }}
        currentUserId="owner-456"
        onUpdated={onUpdated}
      />,
    );

    expect(container).toBeEmptyDOMElement();
    expect(workspaceService.updateMemberRole).not.toHaveBeenCalled();
  });

  it("does not submit an unchanged role", () => {
    render(
      <WorkspaceMemberRoleEditor
        workspaceId={workspaceId}
        member={member}
        currentUserId="owner-456"
        onUpdated={onUpdated}
      />,
    );

    expect(
      screen.getByRole("button", { name: "Update role" }),
    ).toBeDisabled();

    expect(workspaceService.updateMemberRole).not.toHaveBeenCalled();
  });

  it("shows an error when the API rejects the role change", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.updateMemberRole)
      .mockRejectedValue(new Error("Forbidden"));

    render(
      <WorkspaceMemberRoleEditor
        workspaceId={workspaceId}
        member={member}
        currentUserId="owner-456"
        onUpdated={onUpdated}
      />,
    );

    await user.selectOptions(
      screen.getByRole("combobox", {
        name: "Role for member@example.com",
      }),
      "Admin",
    );

    await user.click(
      screen.getByRole("button", { name: "Update role" }),
    );

    expect(
      await screen.findByRole("alert"),
    ).toHaveTextContent("Unable to change this member's role");

    expect(onUpdated).not.toHaveBeenCalled();
  });
});
