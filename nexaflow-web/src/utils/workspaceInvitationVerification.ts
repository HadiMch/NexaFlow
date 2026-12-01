import type {
  WorkspaceInvitationCredentials,
} from "../types/workspaceInvitation";

const GUID_PATTERN =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";

const TOKEN_PATTERN = /^[A-Za-z0-9_-]{42}[AEIMQUYcgkosw048]$/;

export function parseWorkspaceInvitationFragment(
  fragment: string,
): WorkspaceInvitationCredentials | null {
  if (!fragment.startsWith("#") || fragment.length > 256) {
    return null;
  }

  const parameters = new URLSearchParams(fragment.slice(1));

  if (
    parameters.size !== 2 ||
    parameters.getAll("invitationId").length !== 1 ||
    parameters.getAll("token").length !== 1
  ) {
    return null;
  }

  const invitationId = parameters.get("invitationId");
  const token = parameters.get("token");

  if (
    !invitationId ||
    !GUID_PATTERN.test(invitationId) ||
    invitationId.toLowerCase() === EMPTY_GUID ||
    !token ||
    !TOKEN_PATTERN.test(token)
  ) {
    return null;
  }

  return {
    invitationId: invitationId.toLowerCase(),
    token,
  };
}
