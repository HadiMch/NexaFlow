import { MemoryRouter } from "react-router";
import { act, render, screen } from "@testing-library/react";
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

const original: Workspace = {
  id: "workspace",
  name: "Engineering",
  role: "Owner",
  createdAt: "",
  lifecycleStatus: "Active",
  deletionRequestedAt: null,
  purgeEligibleAt: null,
};

const updated: Workspace = {
  ...original,
  role: "Admin",
};

function authenticate(workspace: Workspace) {
  vi.mocked(useAuth).mockReturnValue({
    status: "authenticated",
    user: {
      id: "account",
      sessionId: "1234567890abcdef1234567890abcdef",
      email: "account@example.com",
      workspaces: [workspace],
    },
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  });
}

describe("workspace role response ordering", () => {
  it("rejects an older list containing outdated ownership", async () => {
    vi.resetAllMocks();

    let resolveOld!: (items: Workspace[]) => void;

    authenticate(original);

    vi.mocked(workspaceService.getAll)
      .mockImplementationOnce(() => new Promise((resolve) => {
        resolveOld = resolve;
      }))
      .mockResolvedValueOnce([updated]);

    const { rerender } = render(<MemoryRouter><Workspaces /></MemoryRouter>);

    authenticate(updated);

    rerender(<MemoryRouter><Workspaces /></MemoryRouter>);

    await screen.findByText("Your role: Admin");

    await act(async () => resolveOld([original]));

    expect(screen.getByText("Your role: Admin"))
      .toBeInTheDocument();

    expect(screen.queryByText("Your role: Owner"))
      .not.toBeInTheDocument();
  });
});
