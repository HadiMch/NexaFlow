type WorkspaceInvitationStatus =
  | "Pending"
  | "Accepted"
  | "Declined"
  | "Revoked"
  | "Expired";

export interface WorkspaceInvitation {
  id: string;
  recipientEmail: string;
  createdAt: string;
  expiresAt: string;
  status: WorkspaceInvitationStatus;
  deliveryStatus?: "Pending" | "Processing" | "Delivered" | "Failed" | "Cancelled" | null;
  deliveredAt?: string | null;
}

export interface WorkspaceInvitationPreview {
  invitationId: string;
  workspaceName: string;
  expiresAt: string;
  alreadyMember: boolean;
}

export interface WorkspaceInvitationCredentials {
  invitationId: string;
  token: string;
}

export interface WorkspaceInvitationResponse {
  status: "Accepted" | "Declined";
}
