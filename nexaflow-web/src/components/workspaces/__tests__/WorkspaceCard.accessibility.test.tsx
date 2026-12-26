import { useState } from "react";
import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import WorkspaceCard from "../WorkspaceCard";
import type { Workspace } from "../../../services/workspaceService";

vi.mock("../WorkspaceMembersPanel", () => ({
  default: () => <div>Members panel content</div>,
}));

vi.mock("../WorkspaceOwnershipTransferPanel", () => ({
  default: () => <div>Ownership panel content</div>,
}));

const workspace = {
  id: "11111111-1111-4111-8111-111111111111",
  name: "Engineering",
  role: "Owner",
  createdAt: "2026-12-01T10:00:00Z",
  lifecycleStatus: "Active",
  deletionRequestedAt: null,
  purgeEligibleAt: null,
} as Workspace;

function Harness() {
  const [membersExpanded, setMembersExpanded] = useState(false);

  return (
    <WorkspaceCard
      workspace={workspace}
      currentUserId="owner-user"
      saving={false}
      editing={false}
      membersExpanded={membersExpanded}
      onToggleMembers={() =>
        setMembersExpanded((previous) => !previous)
      }
      onRename={vi.fn().mockResolvedValue(true)}
      onRequestDeletion={vi.fn().mockResolvedValue(true)}
      onRestore={vi.fn().mockResolvedValue(true)}
      onStartEditing={vi.fn()}
      onFinishEditing={vi.fn()}
      onOwnershipChanged={vi.fn().mockResolvedValue(undefined)}
    />
  );
}

describe("WorkspaceCard accessibility", () => {
  it("keeps all controlled panel targets available while collapsed", () => {
    render(<Harness />);

    const names = [
      "Delete workspace",
      "View members",
      "Ownership transfer",
    ];

    for (const name of names) {
      const button = screen.getByRole("button", { name });
      const targetId = button.getAttribute("aria-controls");

      expect(targetId).toBeTruthy();

      const target = document.getElementById(targetId!);

      expect(target).toBeInTheDocument();
      expect(target).not.toBeVisible();
      expect(button).toHaveAttribute("aria-expanded", "false");
    }
  });

  it("exposes the correct target when each panel is expanded", () => {
    render(<Harness />);

    const deleteButton = screen.getByRole("button", {
      name: "Delete workspace",
    });

    fireEvent.click(deleteButton);

    expect(deleteButton).toHaveAttribute("aria-expanded", "true");

    expect(
      document.getElementById(deleteButton.getAttribute("aria-controls")!),
    ).toBeVisible();

    fireEvent.click(screen.getByRole("button", {
      name: "View members",
    }));

    expect(screen.getByText("Members panel content")).toBeVisible();

    const membersButton = screen.getByRole("button", {
      name: "Hide members",
    });

    expect(membersButton).toHaveAttribute("aria-expanded", "true");

    expect(
      document.getElementById(membersButton.getAttribute("aria-controls")!),
    ).toBeVisible();

    fireEvent.click(screen.getByRole("button", {
      name: "Ownership transfer",
    }));

    expect(screen.getByText("Ownership panel content")).toBeVisible();

    const ownershipButton = screen.getByRole("button", {
      name: "Hide ownership transfer",
    });

    expect(ownershipButton).toHaveAttribute("aria-expanded", "true");

    expect(
      document.getElementById(ownershipButton.getAttribute("aria-controls")!),
    ).toBeVisible();
  });
});