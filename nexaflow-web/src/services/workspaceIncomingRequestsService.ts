import api from "./api";

export interface WorkspaceIncomingRequest {
  id: string;
  workspaceId: string;
  workspaceName: string;
  type: "Invitation" | "OwnershipTransfer";
  createdAt: string;
  expiresAt: string;
}

export async function getWorkspaceIncomingRequests(
  signal?: AbortSignal,
): Promise<WorkspaceIncomingRequest[]> {
  const response = await api.get<WorkspaceIncomingRequest[]>(
    "/workspaces/incoming-requests",
    { signal },
  );

  return response.data;
}