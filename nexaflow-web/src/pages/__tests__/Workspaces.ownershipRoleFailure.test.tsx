import { MemoryRouter } from "react-router";
import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import Workspaces from "../Workspaces";
import { useAuth } from "../../context/AuthContext";
import { workspaceService } from "../../services/workspaceService";

import type { Workspace } from "../../services/workspaceService";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/workspaceService", () => ({
  workspaceService: {
    getAll: vi.fn(),
  },
}));

const workspace: Workspace = {
  id: "workspace",
  name: "Engineering",
  role: "Owner",
  createdAt: "",
  lifecycleStatus: "Active",
  deletionRequestedAt: null,
  purgeEligibleAt: null,
};

function authenticate(role: Workspace["role"]) {
  vi.mocked(useAuth).mockReturnValue({
    status: "authenticated",
    user: {
      id: "account",
      sessionId: "1234567890abcdef1234567890abcdef",
      email: "account@example.com",
      workspaces: [{ ...workspace, role }],
    },
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  });
}

describe("ownership role synchronization failure", () => {
  it("removes outdated owner controls when refresh fails", async () => {
    vi.resetAllMocks();

    authenticate("Owner");

    vi.mocked(workspaceService.getAll)
      .mockResolvedValueOnce([workspace])
      .mockRejectedValueOnce(new Error("Network unavailable"));

    const { rerender } = render(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Your role: Owner");

    authenticate("Admin");

    rerender(<MemoryRouter><Workspaces /></MemoryRouter>);

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to load workspaces.");

    expect(screen.queryByText("Your role: Owner"))
      .not.toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: "Ownership transfer",
    })).not.toBeInTheDocument();
  });
});
