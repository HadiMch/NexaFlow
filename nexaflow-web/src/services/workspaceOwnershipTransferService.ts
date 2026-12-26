import axios from "axios";
import api from "./api";

import type {
  WorkspaceOwnershipTransfer,
  WorkspaceOwnershipTransferIssuance,
  CreateWorkspaceOwnershipTransferRequest,
  AcceptWorkspaceOwnershipTransferRequest,
} from "../types/workspaceOwnershipTransfer";

function managementPath(workspaceId: string): string {
  return `/workspaces/${encodeURIComponent(workspaceId)}/ownership-transfers`;
}

function recipientPath(transferId: string): string {
  return `/workspace-ownership-transfers/${encodeURIComponent(transferId)}`;
}

export const workspaceOwnershipTransferService = {
  async issue(
    workspaceId: string,
    recipientUserId: string,
    password: string,
  ): Promise<WorkspaceOwnershipTransferIssuance> {
    const request: CreateWorkspaceOwnershipTransferRequest = {
      recipientUserId,
      password,
    };

    const response =
      await api.post<WorkspaceOwnershipTransferIssuance>(
        managementPath(workspaceId),
        request,
      );

    return response.data;
  },

  async getPending(
    workspaceId: string,
    signal?: AbortSignal,
  ): Promise<WorkspaceOwnershipTransfer | null> {
    try {
      const response = await api.get<WorkspaceOwnershipTransfer>(
        `${managementPath(workspaceId)}/pending`,
        { signal },
      );

      return response.data;
    } catch (error: unknown) {
      if (axios.isAxiosError(error) && error.response?.status === 404) {
        return null;
      }

      throw error;
    }
  },

  async accept(
    transferId: string,
    password: string,
  ): Promise<void> {
    const request: AcceptWorkspaceOwnershipTransferRequest = {
      password,
    };

    await api.post(
      `${recipientPath(transferId)}/accept`,
      request,
    );
  },

  async decline(transferId: string): Promise<void> {
    await api.post(`${recipientPath(transferId)}/decline`);
  },

  async cancel(
    workspaceId: string,
    transferId: string,
  ): Promise<void> {
    await api.post(
      `${managementPath(workspaceId)}/${encodeURIComponent(transferId)}/cancel`,
    );
  },
};
