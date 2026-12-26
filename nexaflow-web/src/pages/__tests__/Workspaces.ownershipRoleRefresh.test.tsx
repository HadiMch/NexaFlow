import { MemoryRouter } from "react-router";
import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import Workspaces from "../Workspaces";
import { useAuth } from "../../context/AuthContext";
import { workspaceService } from "../../services/workspaceService";

import type { Workspace } from "../../services/workspaceService";
import type { AuthenticatedUser } from "../../services/authService";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/workspaceService", () => ({
  workspaceService: {
    getAll: vi.fn(),
    getMembers: vi.fn(),
  },
}));

function workspace(role: Workspace["role"]): Workspace {
  return {
    id: "workspace",
    name: "Engineering",
    role,
    createdAt: "",
    lifecycleStatus: "Active",
    deletionRequestedAt: null,
    purgeEligibleAt: null,
  };
}

function account(role: Workspace["role"]): AuthenticatedUser {
  return {
    id: "account",
    sessionId: "1234567890abcdef1234567890abcdef",
    email: "account@example.com",
    workspaces: [workspace(role)],
  };
}

function authenticate(user: AuthenticatedUser) {
  vi.mocked(useAuth).mockReturnValue({
    status: "authenticated",
    user,
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  });
}

describe("workspace ownership role synchronization", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it.each([
    ["Owner", "Admin"],
    ["Member", "Owner"],
    ["Admin", "Owner"],
  ] as const)(
    "updates workspace cards from %s to %s",
    async (before, after) => {
      authenticate(account(before));

      vi.mocked(workspaceService.getAll)
        .mockResolvedValueOnce([workspace(before)])
        .mockResolvedValueOnce([workspace(after)]);

      const { rerender } = render(<MemoryRouter><Workspaces /></MemoryRouter>);

      await screen.findByText(`Your role: ${before}`);

      authenticate(account(after));

      rerender(<MemoryRouter><Workspaces /></MemoryRouter>);

      expect(await screen.findByText(`Your role: ${after}`))
        .toBeInTheDocument();

      expect(screen.queryByText(`Your role: ${before}`))
        .not.toBeInTheDocument();

      expect(workspaceService.getAll).toHaveBeenCalledTimes(2);
    },
  );
});
