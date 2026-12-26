export interface WorkspaceOwnershipTransfer {
  id: string;
  workspaceId: string;
  workspaceName: string;
  requestedByUserId: string;
  recipientUserId: string;
  recipientEmail?: string | null;
  createdAt: string;
  expiresAt: string;
  isExpired: boolean;
}

export interface WorkspaceOwnershipTransferIssuance {
  id: string;
  expiresAt: string;
}

export interface CreateWorkspaceOwnershipTransferRequest {
  recipientUserId: string;
  password: string;
}

export interface AcceptWorkspaceOwnershipTransferRequest {
  password: string;
}
