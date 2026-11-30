import api from "./api";
import type { WorkspaceRole } from "./workspacePermissions";

export interface Workspace {
  id: string;
  name: string;
  role: WorkspaceRole;
  createdAt: string;
}

export interface WorkspaceMember {
  userId: string;
  email: string;
  role: WorkspaceRole;
  joinedAt: string;
}

export type AssignableWorkspaceRole = "Member" | "Admin";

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

  async addMember(
    workspaceId: string,
    userId: string,
  ): Promise<WorkspaceMember> {
    const response = await api.post<WorkspaceMember>(
      `${workspacePath(workspaceId)}/members`,
      { userId: userId.trim() },
    );

    return response.data;
  },

  async addMemberByEmail(
    workspaceId: string,
    email: string,
  ): Promise<WorkspaceMember> {
    const response = await api.post<WorkspaceMember>(
      `${workspacePath(workspaceId)}/members/by-email`,
      { email: email.trim() },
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

  async removeMember(
    workspaceId: string,
    userId: string,
  ): Promise<void> {
    await api.delete(memberPath(workspaceId, userId));
  },
};
