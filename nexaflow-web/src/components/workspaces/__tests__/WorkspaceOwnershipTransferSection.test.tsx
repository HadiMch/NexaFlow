import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import WorkspaceOwnershipTransferSection from "../WorkspaceOwnershipTransferSection";

import type {
  Workspace,
} from "../../../services/workspaceService";

vi.mock("../WorkspaceOwnershipTransferPanel", () => ({
  default: () => <div>Ownership management panel</div>,
}));

const workspace: Workspace = {
  id: "workspace",
  name: "Example workspace",
  role: "Owner",
  createdAt: "",
  lifecycleStatus: "Active",
  deletionRequestedAt: null,
  purgeEligibleAt: null,
};

describe("ownership transfer section", () => {
  it.each(["Owner", "Admin", "Member"] as const)(
    "allows %s to open the ownership section",
    (role) => {
      render(
        <WorkspaceOwnershipTransferSection
          workspace={{ ...workspace, role }}
          currentUserId="account"
          disabled={false}
          onCompleted={vi.fn()}
        />,
      );

      expect(screen.queryByText("Ownership management panel"))
        .not.toBeInTheDocument();

      fireEvent.click(screen.getByRole("button", {
        name: "Ownership transfer",
      }));

      expect(screen.getByText("Ownership management panel"))
        .toBeInTheDocument();

      fireEvent.click(screen.getByRole("button", {
        name: "Hide ownership transfer",
      }));

      expect(screen.getByText("Ownership management panel"))
        .not.toBeVisible();
    },
  );

  it("hides controls without an authenticated user", () => {
    render(
      <WorkspaceOwnershipTransferSection
        workspace={workspace}
        currentUserId=""
        disabled={false}
        onCompleted={vi.fn()}
      />,
    );

    expect(screen.queryByRole("button")).not.toBeInTheDocument();
  });

  it("disables opening during another workspace operation", () => {
    render(
      <WorkspaceOwnershipTransferSection
        workspace={workspace}
        currentUserId="account"
        disabled
        onCompleted={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", {
      name: "Ownership transfer",
    })).toBeDisabled();
  });
});
