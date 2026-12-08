import { createContext, useContext } from "react";
import type { AuthenticatedUser, LoginRequest } from "../services/authService";

export type AuthStatus = "loading" | "authenticated" | "anonymous" | "error";
export interface AuthContextValue {
  user: AuthenticatedUser | null;
  status: AuthStatus;
  login: (credentials: LoginRequest) => Promise<void>;
  loginWithPasskey?: () => Promise<void>;
  presentMfaRecoveryCodes?: (codes: string[]) => void;
  mfaPending?: boolean;
  mfaExpiresAt?: string | null;
  completeMfa?: (
    code: string,
    useRecoveryCode: boolean,
  ) => Promise<void>;
  cancelMfa?: () => void;
  logout: () => Promise<void>;
  refreshSession: (options?: {
    preserveView?: boolean;
  }) => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | undefined>(
  undefined,
);

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used inside AuthProvider.");
  }

  return context;
}