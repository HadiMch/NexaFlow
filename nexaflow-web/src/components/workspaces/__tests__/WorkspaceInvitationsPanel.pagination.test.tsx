import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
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

function invitation(index: number): WorkspaceInvitation {
  return {
    id: `invitation-${index}`,
    recipientEmail: `recipient-${index}@example.com`,
    createdAt: "2026-11-30T10:00:00Z",
    expiresAt: "2099-12-01T10:00:00Z",
    status: "Pending",
  };
}

const firstPage = Array.from(
  { length: 100 },
  (_, index) => invitation(index),
);

const secondPage = [invitation(100)];

describe("Workspace invitation pagination", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(workspaceInvitationService.getAll)
      .mockImplementation(async (_, offset = 0) =>
        offset === 0 ? firstPage : secondPage,
      );
  });

  it("loads the next page without retaining previous rows", async () => {
    const user = userEvent.setup();

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await screen.findByText("recipient-0@example.com");

    await user.click(screen.getByRole("button", {
      name: "Next page",
    }));

    expect(await screen.findByText("recipient-100@example.com"))
      .toBeInTheDocument();

    expect(screen.queryByText("recipient-0@example.com"))
      .not.toBeInTheDocument();

    expect(workspaceInvitationService.getAll)
      .toHaveBeenLastCalledWith(workspaceId, 100);

    expect(screen.getByText("Page 2")).toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Next page",
    })).toBeDisabled();
  });

  it("returns to the previous page", async () => {
    const user = userEvent.setup();

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await screen.findByText("recipient-0@example.com");

    await user.click(screen.getByRole("button", {
      name: "Next page",
    }));

    await screen.findByText("recipient-100@example.com");

    await user.click(screen.getByRole("button", {
      name: "Previous page",
    }));

    expect(await screen.findByText("recipient-0@example.com"))
      .toBeInTheDocument();

    expect(screen.getByText("Page 1")).toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Previous page",
    })).toBeDisabled();
  });

  it("refreshes from the first page", async () => {
    const user = userEvent.setup();

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await screen.findByText("recipient-0@example.com");

    await user.click(screen.getByRole("button", {
      name: "Next page",
    }));

    await screen.findByText("recipient-100@example.com");

    await user.click(screen.getByRole("button", {
      name: "Refresh invitations",
    }));

    expect(await screen.findByText("recipient-0@example.com"))
      .toBeInTheDocument();

    expect(screen.getByText("Page 1")).toBeInTheDocument();
  });

  it("disables forward navigation for an incomplete page", async () => {
    vi.mocked(workspaceInvitationService.getAll)
      .mockResolvedValue(secondPage);

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await screen.findByText("recipient-100@example.com");

    expect(screen.getByRole("button", {
      name: "Next page",
    })).toBeDisabled();

    expect(screen.getByRole("button", {
      name: "Previous page",
    })).toBeDisabled();
  });

  it("allows recovery from an empty additional page", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceInvitationService.getAll)
      .mockImplementation(async (_, offset = 0) =>
        offset === 0 ? firstPage : [],
      );

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await screen.findByText("recipient-0@example.com");

    await user.click(screen.getByRole("button", {
      name: "Next page",
    }));

    expect(await screen.findByText(/No invitations on this page/))
      .toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Next page",
    })).toBeDisabled();

    await user.click(screen.getByRole("button", {
      name: "Previous page",
    }));

    expect(await screen.findByText("recipient-0@example.com"))
      .toBeInTheDocument();

    expect(screen.getByText("Page 1")).toBeInTheDocument();
  });

  it("refreshes an empty additional page safely", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceInvitationService.getAll)
      .mockImplementation(async (_, offset = 0) =>
        offset === 0 ? firstPage : [],
      );

    render(<WorkspaceInvitationsPanel workspaceId={workspaceId} />);

    await screen.findByText("recipient-0@example.com");

    await user.click(screen.getByRole("button", {
      name: "Next page",
    }));

    await screen.findByText(/No invitations on this page/);

    await user.click(screen.getByRole("button", {
      name: "Refresh invitations",
    }));

    expect(await screen.findByText("recipient-0@example.com"))
      .toBeInTheDocument();

    expect(screen.getByText("Page 1")).toBeInTheDocument();
  });
});
