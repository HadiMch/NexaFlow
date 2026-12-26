import type {
  AuthenticatedUser,
} from "../services/authService";

export function getWorkspaceMembershipRevision(
  user: AuthenticatedUser | null,
): string {
  if (!user) return "";

  return JSON.stringify([
    user.id,
    user.sessionId,
    user.workspaces
      .map((workspace) => [
        workspace.id,
        workspace.name,
        workspace.role,
      ])
      .sort((first, second) =>
        first[0].localeCompare(second[0])),
  ]);
}
