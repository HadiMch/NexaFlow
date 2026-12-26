import { beforeEach, describe, expect, it, vi } from "vitest";

import { render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";

import ProtectedRoute from "../ProtectedRoute";
import { useAuth } from "../../context/AuthContext";
import type { AuthContextValue } from "../../context/AuthContext";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/workspaceSelection", () => ({
  getWorkspaceRevision: () => 0,
}));

const authenticatedSession: AuthContextValue = {
  status: "authenticated",
  user: {
    sessionId: "1234567890abcdef1234567890abcdef", id: "account-user",
    email: "account@example.com",
    workspaces: [],
  },
  login: vi.fn(),
  logout: vi.fn(),
  refreshSession: vi.fn(),
};

function renderRoute(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route element={<ProtectedRoute />}>
          <Route path="/account" element={<div>Account page content</div>} />
          <Route path="/security" element={<div>Security page content</div>} />

          <Route
            path="/customers"
            element={<div>Customers page content</div>}
          />

          <Route
            path="/workspaces"
            element={<div>Workspaces page content</div>}
          />
        </Route>

        <Route path="/login" element={<div>Login page content</div>} />
      </Routes>
    </MemoryRouter>,
  );
}

describe("ProtectedRoute account access", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(useAuth).mockReturnValue(authenticatedSession);
  });

  it("allows authenticated users without workspaces to access their account", () => {
    renderRoute("/account");

    expect(screen.getByText("Account page content")).toBeInTheDocument();
  });

  it("redirects anonymous users to login", async () => {
    vi.mocked(useAuth).mockReturnValue({
      ...authenticatedSession,
      status: "anonymous",
      user: null,
    });

    renderRoute("/account");

    expect(await screen.findByText("Login page content")).toBeInTheDocument();

    expect(screen.queryByText("Account page content")).not.toBeInTheDocument();
  });

  it("does not expose account content while authentication is loading", () => {
    vi.mocked(useAuth).mockReturnValue({
      ...authenticatedSession,
      status: "loading",
      user: null,
    });

    renderRoute("/account");

    expect(screen.queryByText("Account page content")).not.toBeInTheDocument();
  });

  it("does not expose account content when session verification fails", () => {
    vi.mocked(useAuth).mockReturnValue({
      ...authenticatedSession,
      status: "error",
      user: null,
    });

    renderRoute("/account");

    expect(screen.queryByText("Account page content")).not.toBeInTheDocument();
  });

  it("continues blocking business pages without a workspace", () => {
    renderRoute("/customers");

    expect(
      screen.queryByText("Customers page content"),
    ).not.toBeInTheDocument();
  });

  it("preserves access to workspace management", () => {
    renderRoute("/workspaces");

    expect(screen.getByText("Workspaces page content")).toBeInTheDocument();
  });
});


describe("ProtectedRoute security access", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(useAuth).mockReturnValue(authenticatedSession);
  });

  it("allows authenticated users without workspaces", () => {
    renderRoute("/security");
    expect(screen.getByText("Security page content")).toBeInTheDocument();
  });

  it("redirects anonymous users to login", async () => {
    vi.mocked(useAuth).mockReturnValue({
      ...authenticatedSession,
      status: "anonymous",
      user: null,
    });

    renderRoute("/security");

    expect(await screen.findByText("Login page content")).toBeInTheDocument();
    expect(screen.queryByText("Security page content")).not.toBeInTheDocument();
  });

  it.each(["loading", "error"] as const)(
    "does not expose security content during %s",
    (status) => {
      vi.mocked(useAuth).mockReturnValue({
        ...authenticatedSession,
        status,
        user: null,
      });

      renderRoute("/security");

      expect(screen.queryByText("Security page content")).not.toBeInTheDocument();
    },
  );
});