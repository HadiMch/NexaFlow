export interface MfaLoginChallenge {
  requiresMfa: true;
  challengeToken: string;
  expiresAt: string;
}

export interface MfaLoginVerificationRequest {
  challengeToken: string;
  code: string;
  useRecoveryCode: boolean;
}

export interface MfaStatus {
  available: boolean;
  enabled: boolean;
  enrollmentPending: boolean;
  enabledAt: string | null;
  remainingRecoveryCodes: number;
}

export interface MfaEnrollment {
  key: string;
  enrollmentUri: string;
  expiresAt: string;
}

export interface MfaRecoveryCodes {
  recoveryCodes: string[];
}

export interface MfaManagementRequest {
  password: string;
  code: string;
  useRecoveryCode: boolean;
}
