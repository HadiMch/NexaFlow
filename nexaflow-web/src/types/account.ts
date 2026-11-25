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
