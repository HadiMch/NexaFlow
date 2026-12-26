import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import WorkspaceOwnershipTransferContent from "../WorkspaceOwnershipTransferContent";

import type { Workspace } from "../../../services/workspaceService";

vi.mock("../WorkspaceOwnershipTransferOwnerForm", () => ({
  default: () => <div>Owner issuance controls</div>,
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

const transfer = {
  id: "transfer",
  workspaceId: "workspace",
  workspaceName: "Example workspace",
  requestedByUserId: "owner",
  recipientUserId: "recipient",
  createdAt: "2026-12-01T10:00:00Z",
  lifecycleStatus: "Active",
  deletionRequestedAt: null,
  purgeEligibleAt: null,
  expiresAt: "2026-12-02T10:00:00Z",
  isExpired: false,
};

describe("ownership transfer content", () => {
  it("shows issuance controls only to the owner", () => {
    render(
      <WorkspaceOwnershipTransferContent
        workspace={workspace}
        currentUserId="owner"
        transfer={null}
        submitting={false}
        execute={vi.fn()}
      />,
    );

    expect(screen.getByText("Owner issuance controls"))
      .toBeInTheDocument();
  });

  it.each(["Member", "Admin"] as const)(
    "allows the designated recipient with role %s to respond",
    (role) => {
      render(
        <WorkspaceOwnershipTransferContent
          workspace={{ ...workspace, role }}
          currentUserId="recipient"
          transfer={transfer}
          submitting={false}
          execute={vi.fn()}
        />,
      );

      expect(screen.getByRole("button", {
        name: "Accept ownership",
      })).toBeInTheDocument();

      expect(screen.queryByText("Owner issuance controls"))
        .not.toBeInTheDocument();
    },
  );

  it("does not offer unrelated members ownership controls", () => {
    render(
      <WorkspaceOwnershipTransferContent
        workspace={{ ...workspace, role: "Member" }}
        currentUserId="unrelated"
        transfer={transfer}
        submitting={false}
        execute={vi.fn()}
      />,
    );

    expect(screen.queryByRole("button", {
      name: "Accept ownership",
    })).not.toBeInTheDocument();

    expect(screen.queryByText("Owner issuance controls"))
      .not.toBeInTheDocument();
  });

  it("allows the owner to cancel an expired transfer", () => {
    render(
      <WorkspaceOwnershipTransferContent
        workspace={workspace}
        currentUserId="owner"
        transfer={{ ...transfer, isExpired: true }}
        submitting={false}
        execute={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", {
      name: "Cancel ownership transfer",
    })).toBeEnabled();
  });
});
