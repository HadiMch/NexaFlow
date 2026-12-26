import api from "./api";
import type { WorkspaceRole } from "./workspacePermissions";

export interface Workspace {
  id: string;
  name: string;
  role: WorkspaceRole;
  createdAt: string;
  lifecycleStatus: "Active" | "PendingDeletion";
  deletionRequestedAt: string | null;
  purgeEligibleAt: string | null;
}

export interface WorkspaceMember {
  userId: string;
  email: string;
  role: WorkspaceRole;
  joinedAt: string;
}

export type AssignableWorkspaceRole = "Member" | "Admin";

export interface WorkspaceRestorationResult {
  workspaceId: string;
  restoredAt: string;
}

function workspacePath(workspaceId: string): string {
  return `/workspaces/${encodeURIComponent(workspaceId)}`;
}

function memberPath(
  workspaceId: string,
  userId: string,
): string {
  return `${workspacePath(workspaceId)}/members/${encodeURIComponent(userId)}`;
}

export const workspaceService = {
  async getAll(): Promise<Workspace[]> {
    const response = await api.get<Workspace[]>("/workspaces");
    return response.data;
  },

  async create(name: string): Promise<Workspace> {
    const response = await api.post<Workspace>("/workspaces", {
      name: name.trim(),
    });

    return response.data;
  },

  async rename(
    workspaceId: string,
    name: string,
  ): Promise<Workspace> {
    const response = await api.patch<Workspace>(
      workspacePath(workspaceId),
      { name: name.trim() },
    );

    return response.data;
  },

  async getMembers(workspaceId: string): Promise<WorkspaceMember[]> {
    const response = await api.get<WorkspaceMember[]>(
      `${workspacePath(workspaceId)}/members`,
    );

    return response.data;
  },

  async updateMemberRole(
    workspaceId: string,
    userId: string,
    role: AssignableWorkspaceRole,
  ): Promise<WorkspaceMember> {
    const response = await api.patch<WorkspaceMember>(
      `${memberPath(workspaceId, userId)}/role`,
      { role },
    );

    return response.data;
  },

  async requestDeletion(workspaceId: string): Promise<{
    workspaceId: string;
    deletionRequestedAt: string;
    purgeEligibleAt: string;
  }> {
    const response = await api.delete<{
      workspaceId: string;
      deletionRequestedAt: string;
      purgeEligibleAt: string;
    }>(workspacePath(workspaceId));

    return response.data;
  },

  async restore(
    workspaceId: string,
  ): Promise<WorkspaceRestorationResult> {
    const response = await api.post<WorkspaceRestorationResult>(
      `${workspacePath(workspaceId)}/restore`,
    );

    return response.data;
  },
  async leaveWorkspace(workspaceId: string): Promise<void> {
    await api.delete(`${workspacePath(workspaceId)}/membership`);
  },

  async removeMember(
    workspaceId: string,
    userId: string,
  ): Promise<void> {
    await api.delete(memberPath(workspaceId, userId));
  },
};
