import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import WorkspacePendingOwnershipTransfer from "../WorkspacePendingOwnershipTransfer";

const transfer = {
  id: "transfer",
  workspaceId: "workspace",
  workspaceName: "Example",
  requestedByUserId: "owner",
  recipientUserId: "recipient",
  createdAt: "2026-12-01T10:00:00Z",
  expiresAt: "2026-12-02T10:00:00Z",
  isExpired: false,
};

describe("pending ownership transfer display", () => {
  it("requires explicit cancellation confirmation", () => {
    const cancel = vi.fn().mockResolvedValue(true);

    render(
      <WorkspacePendingOwnershipTransfer
        transfer={transfer}
        submitting={false}
        onCancel={cancel}
      />,
    );

    fireEvent.click(screen.getByRole("button", {
      name: "Cancel ownership transfer",
    }));

    expect(cancel).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", {
      name: "Confirm cancellation",
    }));

    expect(cancel).toHaveBeenCalledOnce();
  });

  it("allows keeping the existing transfer", () => {
    const cancel = vi.fn().mockResolvedValue(true);

    render(
      <WorkspacePendingOwnershipTransfer
        transfer={transfer}
        submitting={false}
        onCancel={cancel}
      />,
    );

    fireEvent.click(screen.getByRole("button", {
      name: "Cancel ownership transfer",
    }));

    fireEvent.click(screen.getByRole("button", {
      name: "Keep transfer",
    }));

    expect(cancel).not.toHaveBeenCalled();
  });

  it("displays expired transfers with cancellation available", () => {
    render(
      <WorkspacePendingOwnershipTransfer
        transfer={{ ...transfer, isExpired: true }}
        submitting={false}
        onCancel={vi.fn()}
      />,
    );

    expect(screen.getByText(
      "Ownership transfer expired",
    )).toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Cancel ownership transfer",
    })).toBeEnabled();
  });
});
