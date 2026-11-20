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

    // Invalidate API responses from the previous session.
    invalidateSessionGeneration();

    clearCsrfToken();
    clearWorkspace();

    setUser(null);
    setStatus("anonymous");
  }, []);

  useEffect(() => {
    const unsubscribeLocal = onSessionExpired(() => {
      invalidateLocalSession();
      broadcastSessionEnd();
    });

    const unsubscribeCrossTab = subscribeToSessionBroadcast(() => {
      // Do not broadcast a received notification again.
      invalidateLocalSession();
    });

    return () => {
      unsubscribeLocal();
      unsubscribeCrossTab();
    };
  }, [invalidateLocalSession]);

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

        if (axios.isAxiosError(error) && error.response?.status === 401) {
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

      if (axios.isAxiosError(error) && error.response?.status === 401) {
        clearWorkspace();
        setUser(null);
        setStatus("anonymous");
      } else {
        setStatus("error");
      }
    }
  }, [isCurrentOperation]);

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
      // Server confirmation is required before local logout.
      await authService.logout();

      if (!isCurrentOperation(id)) {
        return;
      }

      invalidateLocalSession();
      broadcastSessionEnd();
    } finally {
      logoutInProgress.current = false;
    }
  }, [isCurrentOperation, invalidateLocalSession]);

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
