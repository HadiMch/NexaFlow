import type { AuthenticatedUser } from "./authService";

export type WorkspaceRole = "Member" | "Admin" | "Owner";

export function getWorkspaceRole(
  user: AuthenticatedUser | null,
  workspaceId: string | null,
): WorkspaceRole | null {
  if (!user || !workspaceId) {
    return null;
  }

  const membership = user.workspaces.find(
    (workspace) => workspace.id === workspaceId,
  );

  if (!membership) {
    return null;
  }

  switch (membership.role) {
    case "Member":
    case "Admin":
    case "Owner":
      return membership.role;

    default:
      return null;
  }
}

export function canDeleteWorkspaceRecords(
  user: AuthenticatedUser | null,
  workspaceId: string | null,
): boolean {
  const role = getWorkspaceRole(user, workspaceId);

  return role === "Admin" || role === "Owner";
}
