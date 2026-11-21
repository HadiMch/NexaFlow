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

    // Reject responses belonging to the previous session.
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
      // Do not rebroadcast received session-end messages.
      invalidateLocalSession();
    });

    return () => {
      unsubscribeLocal();
      unsubscribeCrossTab();
    };
  }, [endSessionAcrossTabs, invalidateLocalSession]);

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
          // Anonymous startup is normal; do not broadcast logout.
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
          // A previously authenticated session is no longer valid.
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
      // A successful response confirms server-side logout.
      await authService.logout();

      if (isCurrentOperation(id)) {
        endSessionAcrossTabs();
      }
    } catch (error) {
      if (isUnauthorized(error)) {
        // The server no longer recognizes this session.
        // Treat this as an already-ended session.
        if (isCurrentOperation(id)) {
          endSessionAcrossTabs();
        }

        return;
      }

      // Network errors, 400, 403 and 5xx do not prove logout.
      // Preserve existing state and propagate the failure.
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
