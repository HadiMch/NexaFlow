import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";

import ProtectedRoute from "../ProtectedRoute";
import { useAuth } from "../../context/AuthContext";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

const emptyUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
  email: "member@example.com",
  workspaces: [],
};

function setAuth(
  status: "authenticated" | "loading",
  workspaces = emptyUser.workspaces,
) {
  vi.mocked(useAuth).mockReturnValue({
    status,
    user: {
      ...emptyUser,
      workspaces,
    },
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  });
}

function TestApp() {
  return (
    <MemoryRouter initialEntries={["/customers"]}>
      <Routes>
        <Route element={<ProtectedRoute />}>
          <Route
            path="/workspaces"
            element={<p>Workspace creation available</p>}
          />
          <Route
            path="/customers"
            element={<p>Protected customer records</p>}
          />
        </Route>
      </Routes>
    </MemoryRouter>
  );
}

describe("Workspace Management route access", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setAuth("authenticated");
  });

  it("blocks business pages without workspace membership", () => {
    render(<TestApp />);

    expect(
      screen.queryByText("Protected customer records"),
    ).not.toBeInTheDocument();

    expect(
      screen.getByRole("heading", {
        name: "No workspace available",
      }),
    ).toBeInTheDocument();
  });

  it("allows users without a workspace to reach creation", async () => {
    const user = userEvent.setup();

    render(<TestApp />);

    await user.click(
      screen.getByRole("link", {
        name: "Create Workspace",
      }),
    );

    expect(
      screen.getByText("Workspace creation available"),
    ).toBeInTheDocument();
  });

  it("keeps business content hidden while session reloads", () => {
    setAuth("loading");

    render(<TestApp />);

    expect(
      screen.queryByText("Protected customer records"),
    ).not.toBeInTheDocument();

    expect(
      screen.getByRole("status"),
    ).toBeInTheDocument();
  });

  it("allows business access after membership is restored", () => {
    setAuth("authenticated", [
      {
        id: "11111111-1111-4111-8111-111111111111",
        name: "Engineering",
        role: "Owner",
      },
    ]);

    render(<TestApp />);

    expect(
      screen.getByText("Protected customer records"),
    ).toBeInTheDocument();
  });
});
