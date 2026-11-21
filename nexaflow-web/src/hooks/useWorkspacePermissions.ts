import { useAuth } from "../context/AuthContext";
import { getWorkspaceId } from "../services/workspaceSelection";
import {
  canDeleteWorkspaceRecords,
  getWorkspaceRole,
} from "../services/workspacePermissions";

export function useWorkspacePermissions() {
  const { user } = useAuth();
  const workspaceId = getWorkspaceId();

  return {
    workspaceId,
    role: getWorkspaceRole(user, workspaceId),
    canDelete: canDeleteWorkspaceRecords(user, workspaceId),
  };
}
