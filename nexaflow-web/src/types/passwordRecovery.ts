export interface RequestPasswordResetRequest {
  email: string;
}

export interface RequestPasswordResetResponse {
  message: string;
}

export interface PasswordResetVerification {
  requestId: string;
  token: string;
}

export interface ConfirmPasswordResetRequest
  extends PasswordResetVerification {
  newPassword: string;
  confirmNewPassword: string;
}

export interface ConfirmPasswordResetResponse {
  message: string;
  requiresReauthentication: boolean;
}

export interface PasswordResetCredentials {
  newPassword: string;
  confirmNewPassword: string;
}
