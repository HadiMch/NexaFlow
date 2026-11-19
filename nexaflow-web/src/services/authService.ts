import api, { clearCsrfToken } from "./api";

export interface UserWorkspace {
  id: string;
  name: string;
  role: string;
}

export interface AuthenticatedUser {
  id: string;
  email: string;
  workspaces: UserWorkspace[];
}

export interface LoginRequest {
  email: string;
  password: string;
}

export const authService = {
  async login(credentials: LoginRequest): Promise<AuthenticatedUser> {
    const response = await api.post<AuthenticatedUser>(
      "/auth/login",
      credentials,
    );

    // Do not reuse the anonymous CSRF token after login.
    clearCsrfToken();

    return response.data;
  },

  async getCurrentUser(): Promise<AuthenticatedUser> {
    const response = await api.get<AuthenticatedUser>("/auth/me");

    return response.data;
  },

  async logout(): Promise<void> {
    // The backend must terminate the authentication session.
    await api.post<void>("/auth/logout");

    // Only clear the token after confirmed server logout.
    clearCsrfToken();
  },
};
