import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, fireEvent } from "@testing-library/react";
import WorkspaceSelector from "../WorkspaceSelector";
import { AuthContext } from "../../../context/AuthContext";
import type { AuthContextValue } from "../../../context/AuthContext";
import {getWorkspaceId, selectWorkspaceAndPersist,} from "../../../services/workspaceSelection";

vi.mock("../../../services/workspaceSelection", () => ({getWorkspaceId: vi.fn(), selectWorkspaceAndPersist: vi.fn(),}));

const user = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
  email: "test@example.com",
  workspaces: [{
      id: "11111111-1111-4111-8111-111111111111",
      name: "Workspace A",
      role: "Owner",
    },
    {
      id: "22222222-2222-4222-8222-222222222222",
      name: "Workspace B",
      role: "Member",
    },
  ],
};

function renderSelector(currentUser: typeof user | null = user) {
  const context: AuthContextValue = {
    user: currentUser,
    status: currentUser ? "authenticated" : "anonymous",
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };

  return render(<AuthContext.Provider value={context}> <WorkspaceSelector /> </AuthContext.Provider>,);
}

describe("WorkspaceSelector", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(getWorkspaceId).mockReturnValue(user.workspaces[0].id);
  });


  it("displays only the authenticated user's workspaces", () => {
    renderSelector();

    const selector = screen.getByRole("combobox", {name: "Active workspace",});

    expect(selector).toHaveValue(user.workspaces[0].id);
    expect(screen.getAllByRole("option")).toHaveLength(2);
    expect(screen.getByRole("option", {name: "Workspace A",}),).toBeInTheDocument();
    expect(screen.getByRole("option", {name: "Workspace B",}),).toBeInTheDocument();
  });


  it("does not render without an authenticated user", () => {
    renderSelector(null);
    expect(screen.queryByRole("combobox", {name: "Active workspace",}),).not.toBeInTheDocument();
  });


  it("keeps selection available when only one workspace exists", () => {
    renderSelector({...user, workspaces: [user.workspaces[0]],});

    expect(screen.getByRole("combobox", {name: "Active workspace",}),).toBeEnabled();
  });


  it("shows an error when workspace selection is rejected", () => {
    vi.mocked(selectWorkspaceAndPersist).mockImplementation(() => {
      throw new Error("Workspace access denied");
    });

    renderSelector();

    fireEvent.change(
      screen.getByRole("combobox", {name: "Active workspace",}),{
        target: {value: user.workspaces[1].id,},
      },
    );
    expect(screen.getByRole("alert")).toHaveTextContent("Unable to switch workspace.",);
    expect(selectWorkspaceAndPersist).toHaveBeenCalledWith(user, user.workspaces[1].id);
  });
});