import { afterEach, beforeEach, describe, expect, it } from "vitest";

import type { AuthenticatedUser } from "../authService";

import {
  clearWorkspace,
  getWorkspaceId,
  initializeWorkspace,
  selectWorkspace,
} from "../workspaceSelection";

const user: AuthenticatedUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "user-123",
  email: "test@example.com",
  workspaces: [
    {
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

describe("Workspace selection security", () => {
  beforeEach(() => {
    sessionStorage.clear();
    clearWorkspace();
  });

  afterEach(() => {
    clearWorkspace();
    sessionStorage.clear();
  });

  it("selects an authorized workspace", () => {
    const selected = initializeWorkspace(user);

    expect(selected).toBe(user.workspaces[0].id);
    expect(getWorkspaceId()).toBe(selected);
  });

  it("rejects unauthorized workspace selection", () => {
    initializeWorkspace(user);

    expect(() =>
      selectWorkspace(user, "33333333-3333-4333-8333-333333333333"),
    ).toThrow("Workspace is not available to this user.");

    expect(getWorkspaceId()).toBe(user.workspaces[0].id);
  });

  it("restores only a currently authorized preference", () => {
    initializeWorkspace(user);
    selectWorkspace(user, user.workspaces[1].id);

    expect(initializeWorkspace(user)).toBe(user.workspaces[1].id);

    const reducedMembership: AuthenticatedUser = {
      ...user,
      workspaces: [user.workspaces[0]],
    };

    expect(initializeWorkspace(reducedMembership)).toBe(user.workspaces[0].id);
  });

  it("rejects selection from another user session", () => {
    initializeWorkspace(user);

    const anotherUser: AuthenticatedUser = {
      ...user,
      id: "another-user",
    };

    expect(() => selectWorkspace(anotherUser, user.workspaces[1].id)).toThrow(
      "Workspace session mismatch.",
    );
  });

  it("clears active workspace on logout", () => {
    initializeWorkspace(user);

    clearWorkspace();

    expect(getWorkspaceId()).toBeNull();
  });

  it("fails closed when the user has no workspaces", () => {
    const userWithoutWorkspaces: AuthenticatedUser = {
      ...user,
      workspaces: [],
    };

    expect(initializeWorkspace(userWithoutWorkspaces)).toBeNull();

    expect(getWorkspaceId()).toBeNull();
  });
});
