import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { useState } from "react";
import { MemoryRouter, Route, Routes } from "react-router";

import { AuthContext } from "../../context/AuthContext";
import type { AuthenticatedUser } from "../../services/authService";
import {
  clearWorkspace,
  initializeWorkspace,
} from "../../services/workspaceSelection";
import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

import ProtectedRoute from "../ProtectedRoute";

const accountA: AuthenticatedUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "account-a",
  email: "account-a@example.com",
  workspaces: [
    {
      id: "shared-workspace",
      name: "Shared Workspace",
      role: "Owner",
    },
  ],
};

const accountB: AuthenticatedUser = {
  ...accountA,
  sessionId: "abcdef1234567890abcdef1234567890",
  id: "account-b",
  email: "account-b@example.com",
};

function PrivatePage() {
  const [value, setValue] = useState("");

  return (
    <div>
      <input
        aria-label="Private information"
        value={value}
        onChange={(event) => setValue(event.target.value)}
      />
    </div>
  );
}

function ProtectedApp({ user }: { user: AuthenticatedUser }) {
  return (
    <AuthContext.Provider
      value={{
        user,
        status: "authenticated",
        login: vi.fn(),
        logout: vi.fn(),
        refreshSession: vi.fn(),
      }}
    >
      <MemoryRouter>
        <Routes>
          <Route element={<ProtectedRoute />}>
            <Route path="/" element={<PrivatePage />} />
          </Route>
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );
}

describe("ProtectedRoute authentication isolation", () => {
  beforeEach(() => {
    sessionStorage.clear();
    clearWorkspace();
    resetSessionExpiration();
    initializeWorkspace(accountA);
  });

  afterEach(() => {
    clearWorkspace();
    sessionStorage.clear();
  });

  it("clears private state when switching accounts in the same workspace", () => {
    const { rerender } = render(
      <ProtectedApp user={accountA} />,
    );

    fireEvent.change(
      screen.getByLabelText("Private information"),
      { target: { value: "Account A confidential data" } },
    );

    expect(
      screen.getByLabelText("Private information"),
    ).toHaveValue("Account A confidential data");

    initializeWorkspace(accountB);

    rerender(<ProtectedApp user={accountB} />);

    expect(
      screen.getByLabelText("Private information"),
    ).toHaveValue("");
  });

  it("clears private state when the authentication generation changes", () => {
    render(<ProtectedApp user={accountA} />);

    fireEvent.change(
      screen.getByLabelText("Private information"),
      { target: { value: "Previous session confidential data" } },
    );

    act(() => {
      resetSessionExpiration();
    });

    expect(
      screen.getByLabelText("Private information"),
    ).toHaveValue("");
  });

  it("preserves private state when the authentication context is unchanged", () => {
    const { rerender } = render(
      <ProtectedApp user={accountA} />,
    );

    fireEvent.change(
      screen.getByLabelText("Private information"),
      { target: { value: "Current session data" } },
    );

    rerender(<ProtectedApp user={accountA} />);

    expect(
      screen.getByLabelText("Private information"),
    ).toHaveValue("Current session data");
  });
});
