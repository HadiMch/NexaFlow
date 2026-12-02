import { describe, expect, it } from "vitest";

import {
  getWorkspaceMembershipRevision as revision,
} from "../workspaceMembershipRevision";

import type {
  AuthenticatedUser,
} from "../../services/authService";

const user: AuthenticatedUser = {
  id: "account",
  sessionId: "1234567890abcdef1234567890abcdef",
  email: "account@example.com",
  workspaces: [
    { id: "first", name: "First", role: "Owner" },
    { id: "second", name: "Second", role: "Member" },
  ],
};

describe("workspace membership revision", () => {
  it("recognizes unchanged memberships", () => {
    expect(revision(structuredClone(user)))
      .toBe(revision(user));
  });

  it("ignores membership ordering", () => {
    expect(revision({
      ...user,
      workspaces: [...user.workspaces].reverse(),
    })).toBe(revision(user));
  });

  it("detects ownership changes", () => {
    expect(revision({
      ...user,
      workspaces: [
        { ...user.workspaces[0], role: "Admin" },
        user.workspaces[1],
      ],
    })).not.toBe(revision(user));
  });

  it("detects membership removal", () => {
    expect(revision({
      ...user,
      workspaces: [user.workspaces[0]],
    })).not.toBe(revision(user));
  });

  it("detects workspace renaming", () => {
    expect(revision({
      ...user,
      workspaces: [
        { ...user.workspaces[0], name: "Updated" },
        user.workspaces[1],
      ],
    })).not.toBe(revision(user));
  });

  it("isolates different accounts", () => {
    expect(revision({ ...user, id: "another" }))
      .not.toBe(revision(user));
  });

  it("isolates different sessions", () => {
    expect(revision({
      ...user,
      sessionId: "22222222222222222222222222222222",
    })).not.toBe(revision(user));
  });

  it("handles anonymous authentication", () => {
    expect(revision(null)).toBe("");
  });
});
