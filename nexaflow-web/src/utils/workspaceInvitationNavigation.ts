import {
  WORKSPACE_INVITATION_PATH,
} from "../services/workspaceInvitationVerificationSession";

export function isWorkspaceInvitationNavigation(
  pathname: string,
  state: unknown,
): boolean {
  if (pathname === WORKSPACE_INVITATION_PATH) {
    return true;
  }

  return (
    pathname === "/login" &&
    typeof state === "object" &&
    state !== null &&
    "from" in state &&
    state.from === WORKSPACE_INVITATION_PATH
  );
}
