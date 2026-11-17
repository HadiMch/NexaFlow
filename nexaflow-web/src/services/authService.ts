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

    // The anonymous CSRF token must not be reused
    // after establishing an authenticated session.
    clearCsrfToken();

    return response.data;
  },

  async getCurrentUser(): Promise<AuthenticatedUser> {
    const response = await api.get<AuthenticatedUser>("/auth/me");

    return response.data;
  },

  async logout(): Promise<void> {
    await api.post("/auth/logout");

    // Clear the token associated with the ended session.
    clearCsrfToken();
  },
};
