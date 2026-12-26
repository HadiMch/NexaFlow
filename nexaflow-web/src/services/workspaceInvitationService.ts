import api from "./api";

import type {
  WorkspaceInvitation,
  WorkspaceInvitationPreview,
  WorkspaceInvitationResponse,
} from "../types/workspaceInvitation";

function managementPath(workspaceId: string): string {
  return `/workspaces/${encodeURIComponent(workspaceId)}/invitations`;
}

function recipientPath(invitationId: string): string {
  return `/workspace-invitations/${encodeURIComponent(invitationId)}`;
}

export const workspaceInvitationService = {
  async issue(workspaceId: string, email: string): Promise<void> {
    await api.post(managementPath(workspaceId), {
      email: email.trim(),
    });
  },

  async getAll(
    workspaceId: string,
    offset = 0,
  ): Promise<WorkspaceInvitation[]> {
    if (
      !Number.isInteger(offset) ||
      offset < 0 ||
      offset > 100000
    ) {
      throw new Error("Invalid invitation page offset.");
    }

    const endpoint = managementPath(workspaceId);

    const response = offset === 0
      ? await api.get<WorkspaceInvitation[]>(endpoint)
      : await api.get<WorkspaceInvitation[]>(endpoint, {
          params: { limit: 100, offset },
        });

    return response.data;
  },

  async revoke(
    workspaceId: string,
    invitationId: string,
  ): Promise<void> {
    await api.delete(
      `${managementPath(workspaceId)}/${encodeURIComponent(invitationId)}`,
    );
  },

  async preview(
    invitationId: string,
    token: string,
  ): Promise<WorkspaceInvitationPreview> {
    const response = await api.post<WorkspaceInvitationPreview>(
      `${recipientPath(invitationId)}/preview`,
      { token },
    );

    return response.data;
  },

  async respond(
    invitationId: string,
    token: string,
    accept: boolean,
  ): Promise<WorkspaceInvitationResponse> {
    const response = await api.post<WorkspaceInvitationResponse>(
      `${recipientPath(invitationId)}/respond`,
      { token, accept },
    );

    return response.data;
  },
};
