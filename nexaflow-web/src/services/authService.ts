import type {
  MfaLoginChallenge,
  MfaLoginVerificationRequest,
} from "./mfaTypes";
import { isMfaLoginChallenge } from "../utils/mfaValidation";

import {
  getSelectedAccountSession,
  isValidAccountSessionId,
} from "./apiSecurity/accountSessionSelection";
import api, { clearCsrfToken } from "./api";

interface UserWorkspace {
  id: string;
  name: string;
  role: string;
}

export interface AuthenticatedUser {
  sessionId: string;
  id: string;
  email: string;
  displayName?: string | null;
  hasProfilePhoto?: boolean;
  profilePhotoUpdatedAt?: string | null;
  preferredWorkspaceId?: string | null;
  workspaces: UserWorkspace[];
}

export interface RememberedAccountSession {
  sessionId: string;
  email: string;
  expiresAt: string;
}

export interface LoginRequest {
  email: string;
  password: string;
  rememberMe?: boolean;
}

export type LoginResponse = AuthenticatedUser | MfaLoginChallenge;

export const authService = {
  async login(credentials: LoginRequest): Promise<LoginResponse> {
    const response = await api.post<LoginResponse>(
      "/auth/login",
      credentials,
    );

    if (response.status === 202) {
      if (!isMfaLoginChallenge(response.data)) {
        throw new Error("Invalid MFA challenge response.");
      }

      return response.data;
    }

    if (
      response.status !== 200 ||
      typeof response.data !== "object" ||
      response.data === null ||
      !("sessionId" in response.data) ||
      !isValidAccountSessionId(response.data.sessionId)
    ) {
      throw new Error("The server returned an invalid session identifier.");
    }

    // Do not reuse the previous CSRF token after login.
    clearCsrfToken();

    return response.data;
  },

  async getExternalMfaChallenge(): Promise<MfaLoginChallenge> {
    const response = await api.get<unknown>(
      "/auth/mfa/external-challenge",
    );

    if (response.status !== 200 ||
        !isMfaLoginChallenge(response.data)) {
      throw new Error("External MFA challenge is unavailable.");
    }

    return response.data;
  },

  async completeMfa(
    request: MfaLoginVerificationRequest,
  ): Promise<AuthenticatedUser> {
    const response = await api.post<AuthenticatedUser>(
      "/auth/mfa/complete",
      request,
    );

    if (
      response.status !== 200 ||
      !isValidAccountSessionId(response.data?.sessionId)
    ) {
      throw new Error("Invalid MFA authentication response.");
    }

    clearCsrfToken();

    return response.data;
  },

  async getCurrentUser(): Promise<AuthenticatedUser> {
    const response = await api.get<AuthenticatedUser>("/auth/me");

    if (
      !isValidAccountSessionId(response.data.sessionId) ||
      response.data.sessionId !== getSelectedAccountSession()
    ) {
      throw new Error("The server returned an unexpected account session.");
    }

    return response.data;
  },

  async logout(): Promise<void> {
    // The backend must terminate the authentication session.
    await api.post<void>("/auth/logout");

    // Only clear the token after confirmed server logout.
    clearCsrfToken();
  },
};
