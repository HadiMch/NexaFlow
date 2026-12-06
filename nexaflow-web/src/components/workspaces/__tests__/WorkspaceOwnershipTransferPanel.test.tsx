import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import WorkspaceOwnershipTransferPanel from "../WorkspaceOwnershipTransferPanel";
import usePendingOwnershipTransfer from "../usePendingOwnershipTransfer";
import useOwnershipTransferAction from "../useOwnershipTransferAction";

import type { Workspace } from "../../../services/workspaceService";

vi.mock("../usePendingOwnershipTransfer", () => ({
  default: vi.fn(),
}));

vi.mock("../useOwnershipTransferAction", () => ({
  default: vi.fn(),
}));

vi.mock("../WorkspaceOwnershipTransferContent", () => ({
  default: () => <div>Actionable ownership content</div>,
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

describe("ownership panel synchronization", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(usePendingOwnershipTransfer).mockReturnValue({
      transfer: null,
      loading: false,
      error: false,
      ready: true,
      refresh: vi.fn(),
    });

    vi.mocked(useOwnershipTransferAction).mockReturnValue({
      execute: vi.fn(),
      submitting: false,
      error: "",
      success: "",
    });
  });

  function renderPanel() {
    return render(
      <WorkspaceOwnershipTransferPanel
        workspace={workspace}
        currentUserId="owner"
        onCompleted={vi.fn()}
      />,
    );
  }

  it("shows actionable content when ready", () => {
    renderPanel();

    expect(screen.getByText("Actionable ownership content"))
      .toBeInTheDocument();
  });

  it("hides actions during mutation and synchronization", () => {
    vi.mocked(useOwnershipTransferAction).mockReturnValue({
      execute: vi.fn(),
      submitting: true,
      error: "",
      success: "",
    });

    renderPanel();

    expect(screen.queryByText("Actionable ownership content"))
      .not.toBeInTheDocument();

    expect(screen.getByText("Processing ownership operation..."))
      .toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Refresh transfer",
    })).toBeDisabled();
  });

  it("displays synchronization failures without hiding success", () => {
    vi.mocked(useOwnershipTransferAction).mockReturnValue({
      execute: vi.fn(),
      submitting: false,
      error: "Synchronization failed.",
      success: "Ownership operation completed.",
    });

    renderPanel();

    expect(screen.getByRole("alert"))
      .toHaveTextContent("Synchronization failed.");

    expect(screen.getByText("Ownership operation completed."))
      .toBeInTheDocument();
  });
});
