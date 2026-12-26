import type { WorkspaceMember } from "../services/workspaceService";
import type { WorkspaceOwnershipTransfer } from "../types/workspaceOwnershipTransfer";
import type { WorkspaceRole } from "../services/workspacePermissions";

export function getEligibleOwnershipRecipients(
  members: WorkspaceMember[],
  currentUserId: string,
  role: WorkspaceRole,
): WorkspaceMember[] {
  if (role !== "Owner" || !currentUserId) {
    return [];
  }

  return members.filter(
    (member) =>
      member.userId !== currentUserId &&
      (member.role === "Member" || member.role === "Admin"),
  );
}

export function canRespondToOwnershipTransfer(
  transfer: WorkspaceOwnershipTransfer,
  currentUserId: string,
  role: WorkspaceRole,
  now = Date.now(),
): boolean {
  return (
    !!currentUserId &&
    transfer.recipientUserId === currentUserId &&
    transfer.requestedByUserId !== currentUserId &&
    (role === "Member" || role === "Admin") &&
    !transfer.isExpired &&
    Date.parse(transfer.createdAt) <= now &&
    Date.parse(transfer.expiresAt) > now
  );
}

export function canCancelOwnershipTransfer(
  role: WorkspaceRole,
): boolean {
  return role === "Owner";
}
