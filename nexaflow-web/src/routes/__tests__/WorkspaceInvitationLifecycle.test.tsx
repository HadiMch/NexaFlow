import { act, cleanup, fireEvent, render, screen } from "@testing-library/react";
import { BrowserRouter, useNavigate } from "react-router";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import { AuthContext } from "../../context/AuthContext";

import WorkspaceInvitationLifecycle from "../WorkspaceInvitationLifecycle";

import {
  clearWorkspaceInvitation,
  getWorkspaceInvitation,
  WORKSPACE_INVITATION_PATH,
} from "../../services/workspaceInvitationVerificationSession";

import {
  captureInvitation,
  createAuth,
  credentials,
} from "../../pages/__tests__/workspaceInvitationPageTestUtils";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

function NavigationControls() {
  const navigate = useNavigate();

  return (
    <>
      <button onClick={() => navigate("/login", {
        state: { from: WORKSPACE_INVITATION_PATH },
      })}>
        Invitation login
      </button>

      <button onClick={() => navigate("/login")}>
        Ordinary login
      </button>

      <button onClick={() => navigate("/account")}>
        Account
      </button>

      <button onClick={() => navigate(WORKSPACE_INVITATION_PATH)}>
        Invitation
      </button>
    </>
  );
}

function lifecycle(auth = createAuth("anonymous")) {
  return (
    <AuthContext.Provider value={auth}>
      <BrowserRouter>
        <WorkspaceInvitationLifecycle />
        <NavigationControls />
      </BrowserRouter>
    </AuthContext.Provider>
  );
}

describe("Workspace invitation lifecycle", () => {
  beforeEach(() => {
    clearWorkspaceInvitation();
    captureInvitation();
  });

  afterEach(() => {
    cleanup();
    clearWorkspaceInvitation();
    window.history.replaceState(null, "", "/");
  });

  it("retains captured invitation credentials", () => {
    render(lifecycle());

    expect(getWorkspaceInvitation()).toEqual(credentials);
    expect(window.location.hash).toBe("");
  });

  it("retains credentials during invitation login continuation", () => {
    render(lifecycle());

    fireEvent.click(screen.getByRole("button", {
      name: "Invitation login",
    }));

    expect(getWorkspaceInvitation()).toEqual(credentials);

    fireEvent.click(screen.getByRole("button", {
      name: "Invitation",
    }));

    expect(getWorkspaceInvitation()).toEqual(credentials);
  });

  it.each(["Ordinary login", "Account"])(
    "clears credentials when navigating to %s",
    (destination) => {
      render(lifecycle());

      fireEvent.click(screen.getByRole("button", {
        name: destination,
      }));

      expect(getWorkspaceInvitation()).toBeNull();
    },
  );

  it("preserves credentials during initial authentication", () => {
    const { rerender } = render(lifecycle());

    act(() => {
      resetSessionExpiration();
    });

    rerender(lifecycle(createAuth()));

    expect(getWorkspaceInvitation()).toEqual(credentials);
  });

  it("clears credentials on logout", () => {
    const { rerender } = render(
      lifecycle(createAuth()),
    );

    rerender(lifecycle(createAuth("anonymous")));

    expect(getWorkspaceInvitation()).toBeNull();
  });

  it("clears credentials when the authenticated account changes", () => {
    const { rerender } = render(
      lifecycle(createAuth()),
    );

    const other = createAuth();

    other.user = {
      ...other.user!,
      id: "another-user",
    };

    rerender(lifecycle(other));

    expect(getWorkspaceInvitation()).toBeNull();
  });

  it("clears credentials when authentication generation changes", () => {
    render(lifecycle(createAuth()));

    act(() => {
      resetSessionExpiration();
    });

    expect(getWorkspaceInvitation()).toBeNull();
  });

  it("clears credentials when the document is unloaded", () => {
    render(lifecycle());

    act(() => {
      window.dispatchEvent(new Event("pagehide"));
    });

    expect(getWorkspaceInvitation()).toBeNull();
  });
});
