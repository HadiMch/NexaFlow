export interface RegisterAccountRequest {
  email: string;
  password: string;
  confirmPassword: string;
  workspaceName: string;
  displayName?: string;
  profilePhoto?: File | null;
}

export interface ConfirmRegistrationRequest {
  requestId: string;
  token: string;
  password: string;
}

export interface ResendRegistrationRequest {
  email: string;
}

export interface RegistrationAcceptedResponse {
  message: string;
}

export interface ConfirmRegistrationResponse {
  message: string;
  requiresSignIn: boolean;
}

export interface RegistrationVerification {
  requestId: string;
  token: string;
}
