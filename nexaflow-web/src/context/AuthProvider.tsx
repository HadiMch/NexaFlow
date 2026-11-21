import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from "react";
import axios from "axios";

import { clearCsrfToken, onSessionExpired } from "../services/api";
import {
  invalidateSessionGeneration,
  resetSessionExpiration,
} from "../services/apiSecurity/sessionEvents";
import {
  authService,
  type AuthenticatedUser,
  type LoginRequest,
} from "../services/authService";
import {
  clearWorkspace,
  initializeWorkspace,
} from "../services/workspaceSelection";
import {
  broadcastSessionEnd,
  subscribeToSessionBroadcast,
} from "../services/sessionBroadcast";
import { AuthContext, type AuthStatus } from "./AuthContext";

interface AuthProviderProps {
  children: ReactNode;
}

function isUnauthorized(error: unknown): boolean {
  return axios.isAxiosError(error) && error.response?.status === 401;
}

export default function AuthProvider({ children }: AuthProviderProps) {
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [status, setStatus] = useState<AuthStatus>("loading");

  const operationId = useRef(0);
  const logoutInProgress = useRef(false);

  const isCurrentOperation = useCallback(
    (id: number) => operationId.current === id,
    [],
  );

  const invalidateLocalSession = useCallback(() => {
    operationId.current += 1;

    invalidateSessionGeneration();

    clearCsrfToken();
    clearWorkspace();

    setUser(null);
    setStatus("anonymous");
  }, []);

  const endSessionAcrossTabs = useCallback(() => {
    invalidateLocalSession();
    broadcastSessionEnd();
  }, [invalidateLocalSession]);

  useEffect(() => {
    const unsubscribeLocal = onSessionExpired(() => {
      endSessionAcrossTabs();
    });

    const unsubscribeCrossTab = subscribeToSessionBroadcast(() => {
      // Broadcast messages are hints, not authentication proof.
      // Verify the current cookie with the authoritative backend.
      const verificationOperation = operationId.current;

      void authService.getCurrentUser().catch((error: unknown) => {
        if (!isCurrentOperation(verificationOperation)) {
          return;
        }

        if (isUnauthorized(error)) {
          // The server confirmed that this session is invalid.
          // Do not rebroadcast a received notification.
          invalidateLocalSession();
        }

        // Network and server errors are inconclusive.
        // Normal API authorization remains enforced by the backend.
      });
    });

    return () => {
      unsubscribeLocal();
      unsubscribeCrossTab();
    };
  }, [endSessionAcrossTabs, invalidateLocalSession, isCurrentOperation]);

  useEffect(() => {
    let active = true;
    const id = ++operationId.current;

    async function initializeSession() {
      try {
        const currentUser = await authService.getCurrentUser();

        if (!active || !isCurrentOperation(id)) {
          return;
        }

        resetSessionExpiration();
        initializeWorkspace(currentUser);
        setUser(currentUser);
        setStatus("authenticated");
      } catch (error) {
        if (!active || !isCurrentOperation(id)) {
          return;
        }

        if (isUnauthorized(error)) {
          clearCsrfToken();
          clearWorkspace();
          setUser(null);
          setStatus("anonymous");
        } else {
          setStatus("error");
        }
      }
    }

    void initializeSession();

    return () => {
      active = false;

      if (isCurrentOperation(id)) {
        operationId.current += 1;
      }
    };
  }, [isCurrentOperation]);

  const refreshSession = useCallback(async () => {
    const id = ++operationId.current;
    const wasAuthenticated = user !== null;

    setStatus("loading");

    try {
      const currentUser = await authService.getCurrentUser();

      if (!isCurrentOperation(id)) {
        return;
      }

      resetSessionExpiration();
      initializeWorkspace(currentUser);
      setUser(currentUser);
      setStatus("authenticated");
    } catch (error) {
      if (!isCurrentOperation(id)) {
        return;
      }

      if (isUnauthorized(error)) {
        if (wasAuthenticated) {
          endSessionAcrossTabs();
        } else {
          clearCsrfToken();
          clearWorkspace();
          setUser(null);
          setStatus("anonymous");
        }
      } else {
        setStatus("error");
      }
    }
  }, [isCurrentOperation, endSessionAcrossTabs, user]);

  const login = useCallback(
    async (credentials: LoginRequest) => {
      const id = ++operationId.current;

      const authenticatedUser = await authService.login(credentials);

      if (!isCurrentOperation(id)) {
        return;
      }

      resetSessionExpiration();
      initializeWorkspace(authenticatedUser);
      setUser(authenticatedUser);
      setStatus("authenticated");
    },
    [isCurrentOperation],
  );

  const logout = useCallback(async () => {
    if (logoutInProgress.current) {
      return;
    }

    logoutInProgress.current = true;
    const id = ++operationId.current;

    try {
      await authService.logout();

      if (isCurrentOperation(id)) {
        endSessionAcrossTabs();
      }
    } catch (error) {
      if (isUnauthorized(error)) {
        if (isCurrentOperation(id)) {
          endSessionAcrossTabs();
        }

        return;
      }

      // Failure does not prove the server revoked the session.
      throw error;
    } finally {
      logoutInProgress.current = false;
    }
  }, [isCurrentOperation, endSessionAcrossTabs]);

  const value = useMemo(
    () => ({
      user,
      status,
      login,
      logout,
      refreshSession,
    }),
    [user, status, login, logout, refreshSession],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
