import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { MemoryRouter, Route, Routes } from "react-router";

import { AuthContext } from "../../context/AuthContext";
import type { AuthContextValue } from "../../context/AuthContext";
import type { AuthenticatedUser } from "../../services/authService";

import {
  clearWorkspace,
  getWorkspaceId,
  initializeWorkspace,
} from "../../services/workspaceSelection";

import ProtectedRoute from "../ProtectedRoute";

const workspaceA = "11111111-1111-4111-8111-111111111111";
const workspaceB = "22222222-2222-4222-8222-222222222222";

const initialUser: AuthenticatedUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "workspace-isolation-user",
  email: "isolation@example.com",
  workspaces: [
    {
      id: workspaceA,
      name: "Workspace A",
      role: "Admin",
    },
    {
      id: workspaceB,
      name: "Workspace B",
      role: "Member",
    },
  ],
};

function StatefulWorkspacePage() {
  const [count, setCount] = useState(0);

  return (
    <div>
      <output data-testid="workspace-id">{getWorkspaceId()}</output>

      <output data-testid="local-state">{count}</output>

      <button
        type="button"
        onClick={() => setCount((previous) => previous + 1)}
      >
        Increment
      </button>
    </div>
  );
}

function makeContext(user: AuthenticatedUser): AuthContextValue {
  return {
    user,
    status: "authenticated",
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

function ProtectedApp({ user }: { user: AuthenticatedUser }) {
  return (
    <AuthContext.Provider value={makeContext(user)}>
      <MemoryRouter>
        <Routes>
          <Route element={<ProtectedRoute />}>
            <Route path="/" element={<StatefulWorkspacePage />} />
          </Route>
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );
}

describe("ProtectedRoute workspace state isolation", () => {
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    clearWorkspace();
    initializeWorkspace(initialUser);
  });

  afterEach(() => {
    clearWorkspace();
    sessionStorage.clear();
  });

  it("resets page state when the selected workspace is revoked", () => {
    const { rerender } = render(<ProtectedApp user={initialUser} />);

    fireEvent.click(screen.getByRole("button", { name: "Increment" }));

    expect(screen.getByTestId("local-state")).toHaveTextContent("1");
    expect(screen.getByTestId("workspace-id")).toHaveTextContent(workspaceA);

    const updatedUser: AuthenticatedUser = {
      ...initialUser,
      workspaces: [initialUser.workspaces[1]],
    };

    initializeWorkspace(updatedUser);

    rerender(<ProtectedApp user={updatedUser} />);

    expect(screen.getByTestId("workspace-id")).toHaveTextContent(workspaceB);

    expect(screen.getByTestId("local-state")).toHaveTextContent("0");
  });

  it("preserves page state when only the role changes", () => {
    const { rerender } = render(<ProtectedApp user={initialUser} />);

    fireEvent.click(screen.getByRole("button", { name: "Increment" }));

    const updatedUser: AuthenticatedUser = {
      ...initialUser,
      workspaces: [
        {
          ...initialUser.workspaces[0],
          role: "Member",
        },
        initialUser.workspaces[1],
      ],
    };

    initializeWorkspace(updatedUser);

    rerender(<ProtectedApp user={updatedUser} />);

    expect(screen.getByTestId("workspace-id")).toHaveTextContent(workspaceA);

    expect(screen.getByTestId("local-state")).toHaveTextContent("1");
  });

  it("unmounts protected content when all memberships are revoked", () => {
    const { rerender } = render(<ProtectedApp user={initialUser} />);

    expect(screen.getByTestId("workspace-id")).toBeInTheDocument();

    const updatedUser: AuthenticatedUser = {
      ...initialUser,
      workspaces: [],
    };

    initializeWorkspace(updatedUser);

    rerender(<ProtectedApp user={updatedUser} />);

    expect(screen.queryByTestId("workspace-id")).not.toBeInTheDocument();

    expect(
      screen.getByRole("heading", {
        name: "No workspace available",
      }),
    ).toBeInTheDocument();
  });
});
