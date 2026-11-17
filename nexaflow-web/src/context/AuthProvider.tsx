import {useCallback,useEffect,useMemo,useRef,useState,type ReactNode,} from "react";
import axios from "axios";
import { onSessionExpired } from "../services/api";
import {authService,type AuthenticatedUser,type LoginRequest,} from "../services/authService";
import {clearWorkspace,initializeWorkspace,} from "../services/workspaceSelection";
import { AuthContext, type AuthStatus } from "./AuthContext";

interface AuthProviderProps {
  children: ReactNode;
}

export default function AuthProvider({ children }: AuthProviderProps) {
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [status, setStatus] = useState<AuthStatus>("loading");
  const operationId = useRef(0);
  const isCurrentOperation = useCallback((id: number) => operationId.current === id,[],);

  useEffect(() => {
    return onSessionExpired(() => {
      operationId.current += 1;
      clearWorkspace();
      setUser(null);
      setStatus("anonymous");
    });
  }, []);

  useEffect(() => {
    let active = true;
    const id = ++operationId.current;

    async function initializeSession() {
      try {
        const currentUser = await authService.getCurrentUser();

        if (!active || !isCurrentOperation(id)) {
          return;
        }

        initializeWorkspace(currentUser);
        setUser(currentUser);
        setStatus("authenticated");
      }
      catch (error) {
        if (!active || !isCurrentOperation(id)) {
          return;
        }

        if (axios.isAxiosError(error) && error.response?.status === 401) {
          clearWorkspace();
          setUser(null);
          setStatus("anonymous");
        }
        else {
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

      initializeWorkspace(currentUser);
      setUser(currentUser);
      setStatus("authenticated");
    }
    catch (error) {
      if (!isCurrentOperation(id)) {
        return;
      }

      if (axios.isAxiosError(error) && error.response?.status === 401) {
        clearWorkspace();
        setUser(null);
        setStatus("anonymous");
      }
      else {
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

      initializeWorkspace(authenticatedUser);
      setUser(authenticatedUser);
      setStatus("authenticated");
    },
    [isCurrentOperation],
  );

  const logout = useCallback(async () => {
    const id = ++operationId.current;
    await authService.logout();

    if (!isCurrentOperation(id)) {
      return;
    }

    clearWorkspace();
    setUser(null);
    setStatus("anonymous");
  }, [isCurrentOperation]);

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