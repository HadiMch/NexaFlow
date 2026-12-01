import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceInvitationsPanel from "../WorkspaceInvitationsPanel";

import {
  workspaceInvitationService,
} from "../../../services/workspaceInvitationService";

import type {
  WorkspaceInvitation,
} from "../../../types/workspaceInvitation";

vi.mock("../../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    getAll: vi.fn(),
    issue: vi.fn(),
    revoke: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";

const invitation: WorkspaceInvitation = {
  id: "22222222-2222-4222-8222-222222222222",
  recipientEmail: "recipient@example.com",
  createdAt: "2026-11-30T10:00:00Z",
  expiresAt: "2026-12-01T10:00:00Z",
  status: "Pending",
};

describe("WorkspaceInvitationsPanel", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(workspaceInvitationService.getAll)
      .mockResolvedValue([invitation]);
  });

  it("loads invitations for the selected workspace", async () => {
    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    expect(await screen.findByText(invitation.recipientEmail))
      .toBeInTheDocument();

    expect(screen.getByText("Status: Pending"))
      .toBeInTheDocument();

    expect(workspaceInvitationService.getAll)
      .toHaveBeenCalledWith(workspaceId);
  });

  it("displays an empty state", async () => {
    vi.mocked(workspaceInvitationService.getAll)
      .mockResolvedValue([]);

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    expect(await screen.findByText(
      "No invitations have been recorded.",
    )).toBeInTheDocument();
  });

  it("displays a generic loading error", async () => {
    vi.mocked(workspaceInvitationService.getAll)
      .mockRejectedValue(new Error("Internal details"));

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to load workspace invitations.");
  });

  it("refreshes the list on request", async () => {
    const user = userEvent.setup();

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await screen.findByText(invitation.recipientEmail);

    await user.click(screen.getByRole("button", {
      name: "Refresh invitations",
    }));

    await waitFor(() => {
      expect(workspaceInvitationService.getAll)
        .toHaveBeenCalledTimes(2);
    });
  });

  it("requires confirmation before revoking", async () => {
    const user = userEvent.setup();

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await user.click(await screen.findByRole("button", {
      name: "Revoke",
    }));

    expect(workspaceInvitationService.revoke)
      .not.toHaveBeenCalled();

    expect(screen.getByRole("group", {
      name: "Confirm invitation revocation",
    })).toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Cancel revocation",
    }));

    expect(workspaceInvitationService.revoke)
      .not.toHaveBeenCalled();
  });

  it("revokes and refreshes after confirmation", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceInvitationService.revoke)
      .mockResolvedValue(undefined);

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await user.click(await screen.findByRole("button", {
      name: "Revoke",
    }));

    vi.mocked(workspaceInvitationService.getAll)
      .mockResolvedValue([{ ...invitation, status: "Revoked" }]);

    await user.click(screen.getByRole("button", {
      name: "Confirm revocation",
    }));

    expect(await screen.findByText("Status: Revoked"))
      .toBeInTheDocument();

    expect(workspaceInvitationService.revoke)
      .toHaveBeenCalledExactlyOnceWith(
        workspaceId,
        invitation.id,
      );

    expect(screen.queryByRole("button", { name: "Revoke" }))
      .not.toBeInTheDocument();
  });

  it("displays revocation errors without claiming success", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceInvitationService.revoke)
      .mockRejectedValue(new Error("Conflict"));

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await user.click(await screen.findByRole("button", {
      name: "Revoke",
    }));

    await user.click(screen.getByRole("button", {
      name: "Confirm revocation",
    }));

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to revoke this invitation.");

    expect(screen.getByText("Status: Pending"))
      .toBeInTheDocument();
  });

  it.each(["Accepted", "Declined", "Revoked", "Expired"] as const)(
    "does not offer revocation for %s invitations",
    async (status) => {
      vi.mocked(workspaceInvitationService.getAll)
        .mockResolvedValue([{ ...invitation, status }]);

      render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

      await screen.findByText(`Status: ${status}`);

      expect(screen.queryByRole("button", { name: "Revoke" }))
        .not.toBeInTheDocument();
    },
  );

  it("ignores late results from a previous workspace", async () => {
    let resolveOld!: (items: WorkspaceInvitation[]) => void;

    vi.mocked(workspaceInvitationService.getAll)
      .mockReturnValueOnce(new Promise((resolve) => {
        resolveOld = resolve;
      }))
      .mockResolvedValueOnce([]);

    const { rerender } = render(
      <WorkspaceInvitationsPanel workspaceId={workspaceId} />,
    );

    await waitFor(() => {
      expect(workspaceInvitationService.getAll)
        .toHaveBeenCalledOnce();
    });

    rerender(
      <WorkspaceInvitationsPanel workspaceId="other-workspace" />,
    );

    await screen.findByText("No invitations have been recorded.");

    resolveOld([invitation]);

    await waitFor(() => {
      expect(screen.queryByText(invitation.recipientEmail))
        .not.toBeInTheDocument();
    });
  });
});
