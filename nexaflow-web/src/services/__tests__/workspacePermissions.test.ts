import { describe, expect, it } from "vitest";
import type { AuthenticatedUser } from "../authService";
import {
  canDeleteWorkspaceRecords,
  getWorkspaceRole,
} from "../workspacePermissions";

const user: AuthenticatedUser = {
  sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
  email: "test@example.com",
  workspaces: [
    {
      id: "workspace-member",
      name: "Member Workspace",
      role: "Member",
    },
    {
      id: "workspace-admin",
      name: "Admin Workspace",
      role: "Admin",
    },
    {
      id: "workspace-owner",
      name: "Owner Workspace",
      role: "Owner",
    },
  ],
};

describe("workspacePermissions", () => {
  it("denies deletion without authentication", () => {
    expect(canDeleteWorkspaceRecords(null, "workspace-admin")).toBe(false);
  });

  it("denies deletion without a selected workspace", () => {
    expect(canDeleteWorkspaceRecords(user, null)).toBe(false);
  });

  it("denies deletion for an unknown workspace", () => {
    expect(canDeleteWorkspaceRecords(user, "other-workspace")).toBe(false);
  });

  it("denies deletion for Members", () => {
    expect(canDeleteWorkspaceRecords(user, "workspace-member")).toBe(false);
  });

  it("allows deletion for Admins", () => {
    expect(canDeleteWorkspaceRecords(user, "workspace-admin")).toBe(true);
  });

  it("allows deletion for Owners", () => {
    expect(canDeleteWorkspaceRecords(user, "workspace-owner")).toBe(true);
  });

  it("rejects unknown role values", () => {
    const invalidUser: AuthenticatedUser = {
      ...user,
      workspaces: [
        {
          id: "invalid-workspace",
          name: "Invalid Workspace",
          role: "SuperAdmin",
        },
      ],
    };

    expect(getWorkspaceRole(invalidUser, "invalid-workspace")).toBeNull();

    expect(canDeleteWorkspaceRecords(invalidUser, "invalid-workspace")).toBe(
      false,
    );
  });

  it("uses the selected workspace role, not another membership", () => {
    expect(canDeleteWorkspaceRecords(user, "workspace-member")).toBe(false);

    expect(canDeleteWorkspaceRecords(user, "workspace-owner")).toBe(true);
  });
});
