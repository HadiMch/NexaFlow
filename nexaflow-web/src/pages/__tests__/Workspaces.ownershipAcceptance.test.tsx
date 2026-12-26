import { MemoryRouter } from "react-router";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";

import Workspaces from "../Workspaces";
import { useAuth } from "../../context/AuthContext";
import { workspaceService } from "../../services/workspaceService";

import {
  workspaceOwnershipTransferService as service,
} from "../../services/workspaceOwnershipTransferService";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/workspaceService", () => ({
  workspaceService: {
    getAll: vi.fn(),
    getMembers: vi.fn(),
  },
}));

vi.mock("../../services/workspaceOwnershipTransferService", () => ({
  workspaceOwnershipTransferService: {
    getPending: vi.fn(),
    accept: vi.fn(),
  },
}));

describe("workspace ownership acceptance lifecycle", () => {
  it("allows a Member to accept and become Owner", async () => {
    const user = userEvent.setup();

    const workspace = {
      id: "workspace",
      name: "Engineering",
      role: "Member" as const,
      createdAt: "",
      lifecycleStatus: "Active" as const,
      deletionRequestedAt: null,
      purgeEligibleAt: null,
    };

    const refreshSession = vi.fn().mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue({
      status: "authenticated",
      user: {
        id: "recipient",
        sessionId: "1234567890abcdef1234567890abcdef",
        email: "recipient@example.com",
        workspaces: [workspace],
      },
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession,
    });

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([workspace])
      .mockResolvedValue([{ ...workspace, role: "Owner" }]);

    vi.mocked(workspaceService.getMembers).mockResolvedValue([]);

    vi.mocked(service.getPending)
      .mockResolvedValueOnce({
        id: "transfer",
        workspaceId: workspace.id,
        workspaceName: workspace.name,
        requestedByUserId: "previous-owner",
        recipientUserId: "recipient",
        createdAt: new Date().toISOString(),
        expiresAt: new Date(Date.now() + 86400000).toISOString(),
        isExpired: false,
      })
      .mockResolvedValue(null);

    vi.mocked(service.accept).mockResolvedValue(undefined);

    render(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Your role: Member");

    expect(screen.queryByRole("button", {
      name: "View members",
    })).not.toBeInTheDocument();

    await user.click(screen.getByRole("button", {
      name: "Ownership transfer",
    }));

    await user.click(await screen.findByRole("checkbox"));

    await user.type(
      screen.getByLabelText(/Confirm your current password/),
      "ExamplePassword",
    );

    await user.click(screen.getByRole("button", {
      name: "Accept ownership",
    }));

    await waitFor(() =>
      expect(service.accept).toHaveBeenCalledExactlyOnceWith(
        "transfer", "ExamplePassword",
      ),
    );

    expect(await screen.findByText("Your role: Owner"))
      .toBeInTheDocument();

    expect(refreshSession).toHaveBeenCalledExactlyOnceWith({
      preserveView: true,
    });

    expect(screen.getByRole("button", {
      name: "View members",
    })).toBeInTheDocument();
  });
});
