import { render } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { vi } from "vitest";

import WorkspaceInvitation from "../WorkspaceInvitation";

import {
  AuthContext,
  type AuthContextValue,
} from "../../context/AuthContext";

import {
  captureWorkspaceInvitation,
  WORKSPACE_INVITATION_PATH,
} from "../../services/workspaceInvitationVerificationSession";

export const credentials = {
  invitationId: "11111111-1111-4111-8111-111111111111",
  token: "A".repeat(43),
};

export const preview = {
  invitationId: credentials.invitationId,
  workspaceName: "Example business workspace",
  expiresAt: "2099-12-01T10:00:00Z",
  alreadyMember: false,
};

export function captureInvitation() {
  window.history.replaceState(
    null,
    "",
    `${WORKSPACE_INVITATION_PATH}#invitationId=${credentials.invitationId}&token=${credentials.token}`,
  );

  captureWorkspaceInvitation();
}

export function createAuth(
  status: AuthContextValue["status"] = "authenticated",
): AuthContextValue {
  return {
    status,
    user: status === "authenticated"
      ? {
          sessionId: "1234567890abcdef1234567890abcdef",
          id: "invited-user",
          email: "recipient@example.com",
          workspaces: [],
        }
      : null,
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn().mockResolvedValue(undefined),
  };
}

export function invitationPage(auth: AuthContextValue) {
  return (
    <AuthContext.Provider value={auth}>
      <MemoryRouter initialEntries={[WORKSPACE_INVITATION_PATH]}>
        <Routes>
          <Route
            path={WORKSPACE_INVITATION_PATH}
            element={<WorkspaceInvitation />}
          />

          <Route
            path="/login"
            element={<p>Login destination</p>}
          />

          <Route
            path="/workspaces"
            element={<p>Workspaces destination</p>}
          />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>
  );
}

export function renderInvitationPage(
  auth = createAuth(),
) {
  return render(invitationPage(auth));
}
