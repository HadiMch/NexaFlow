export interface AccountProfile {
  id: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  emailConfirmed: boolean;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface UpdateAccountProfileRequest {
  firstName: string;
  lastName: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
}

export interface RequestEmailChangeRequest {
  newEmail: string;
  currentPassword: string;
}

export interface RequestEmailChangeResponse {
  message: string;
  expiresAt: string;
}

export interface ConfirmEmailChangeRequest {
  requestId: string;
  token: string;
}

export interface ConfirmEmailChangeResponse {
  message: string;
  requiresReauthentication: boolean;
}
