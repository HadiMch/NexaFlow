import { accountPasskeyService } from "../services/accountPasskeyService";
import { createMfaChallengeSession } from "../services/mfaChallengeSession";
import { isMfaLoginChallenge } from "../utils/mfaValidation";

import {
  selectAccountSession,
  clearAccountSession,
} from "../services/apiSecurity/accountSessionSelection";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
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
import type { AuthContextValue, AuthStatus } from "../context/AuthContext";

import useSessionVerification from "./useSessionVerification";
import useWorkspaceAccessRefresh from "./useWorkspaceAccessRefresh";

function isUnauthorized(error: unknown): boolean {
  return axios.isAxiosError(error) && error.response?.status === 401;
}

export default function useAuthSession(): AuthContextValue {
  const [user, setUser] = useState<AuthenticatedUser | null>(null);
  const [status, setStatus] = useState<AuthStatus>("loading");

  const [mfaChallenge] = useState(createMfaChallengeSession);
  const [mfaPending, setMfaPending] = useState(false);
  const [mfaExpiresAt, setMfaExpiresAt] = useState<string | null>(null);

  const clearMfaChallenge = useCallback(() => {
    mfaChallenge.clear();
    setMfaPending(false);
    setMfaExpiresAt(null);
  }, [mfaChallenge]);

  const operationId = useRef(0);
  const logoutInProgress = useRef(false);

  const isCurrentOperation = useCallback(
    (id: number) => operationId.current === id,
    [],
  );

  const invalidateLocalSession = useCallback(() => {
    clearMfaChallenge();
    operationId.current += 1;

    // Block responses from the previous authentication session.
    invalidateSessionGeneration();

    clearAccountSession();
    clearCsrfToken();
    clearWorkspace();

    setUser(null);
    setStatus("anonymous");
  }, [clearMfaChallenge]);

  const endSessionAcrossTabs = useCallback(() => {
    invalidateLocalSession();
    broadcastSessionEnd();
  }, [invalidateLocalSession]);

  const verifyBroadcastSession = useSessionVerification({
    operationId,
    invalidateLocalSession,
  });

  // Subscribe to local expiration and cross-tab logout messages.
  useEffect(() => {
    const unsubscribeLocal = onSessionExpired(() => {
      endSessionAcrossTabs();
    });

    const unsubscribeCrossTab = subscribeToSessionBroadcast(() => {
      // Broadcast messages are hints, not authentication proof.
      verifyBroadcastSession();
    });

    return () => {
      unsubscribeLocal();
      unsubscribeCrossTab();
    };
  }, [endSessionAcrossTabs, verifyBroadcastSession]);

  // Keep workspace permissions synchronized after HTTP 403.
  useWorkspaceAccessRefresh({
    operationId,
    status,
    user,
    setUser,
    endSessionAcrossTabs,
  });

  // Restore an existing authentication session on mount.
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
          // Anonymous startup must not broadcast logout.
          clearAccountSession();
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

  const refreshSession = useCallback(async (
    options?: { preserveView?: boolean },
  ) => {
    if (options?.preserveView) {
      if (!user || status !== "authenticated" || logoutInProgress.current) {
        throw new Error("Authentication is unavailable.");
      }

      const refreshId = ++operationId.current;

      try {
        const currentUser = await authService.getCurrentUser();

        if (
          !isCurrentOperation(refreshId) ||
          currentUser.id !== user.id ||
          currentUser.sessionId !== user.sessionId
        ) {
          throw new Error("Authentication changed during refresh.");
        }

        initializeWorkspace(currentUser);
        setUser(currentUser);
        return;
      } catch (error: unknown) {
        if (
          isCurrentOperation(refreshId) &&
          isUnauthorized(error)
        ) {
          endSessionAcrossTabs();
        }

        throw new Error("Unable to synchronize authentication.", {
          cause: error,
        });
      }
    }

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
          clearAccountSession();
          clearCsrfToken();
          clearWorkspace();
          setUser(null);
          setStatus("anonymous");
        }
      } else {
        setStatus("error");
      }
    }
  }, [isCurrentOperation, endSessionAcrossTabs, user, status]);

  const applyAuthenticatedUser = useCallback(
    (authenticatedUser: AuthenticatedUser) => {
      clearMfaChallenge();
      invalidateSessionGeneration();
      resetSessionExpiration();
      selectAccountSession(authenticatedUser.sessionId);
      clearCsrfToken();
      initializeWorkspace(authenticatedUser);
      setUser(authenticatedUser);
      setStatus("authenticated");
    },
    [clearMfaChallenge],
  );

  const login = useCallback(
    async (credentials: LoginRequest) => {
      const id = ++operationId.current;

      clearMfaChallenge();

      const response = await authService.login(credentials);

      if (!isCurrentOperation(id)) {
        return;
      }

      if (isMfaLoginChallenge(response)) {
        if (!mfaChallenge.capture(response)) {
          throw new Error("MFA challenge is unavailable.");
        }

        invalidateSessionGeneration();
        resetSessionExpiration();
        clearAccountSession();
        clearCsrfToken();
        clearWorkspace();

        setMfaPending(true);
        setMfaExpiresAt(response.expiresAt);
        setUser(null);
        setStatus("anonymous");

        return;
      }

      if (!("sessionId" in response)) {
        throw new Error("Invalid authentication response.");
      }

      applyAuthenticatedUser(response);
    },
    [
      isCurrentOperation,
      clearMfaChallenge,
      mfaChallenge,
      applyAuthenticatedUser,
    ],
  );

  const loginWithPasskey = useCallback(
    async () => {
      const id = ++operationId.current;

      clearMfaChallenge();

      const authenticatedUser =
        await accountPasskeyService.authenticate();

      if (!isCurrentOperation(id)) {
        return;
      }

      applyAuthenticatedUser(authenticatedUser);
    },
    [
      isCurrentOperation,
      clearMfaChallenge,
      applyAuthenticatedUser,
    ],
  );
  const cancelMfa = useCallback(() => {
    operationId.current += 1;
    clearMfaChallenge();
  }, [clearMfaChallenge]);

  const completeMfa = useCallback(
    async (code: string, useRecoveryCode: boolean) => {
      const challenge = mfaChallenge.read();

      if (!challenge) {
        clearMfaChallenge();
        throw new Error("MFA challenge has expired.");
      }

      const id = ++operationId.current;
      const generation = mfaChallenge.getGeneration();

      const authenticatedUser = await authService.completeMfa({
        challengeToken: challenge.challengeToken,
        code,
        useRecoveryCode,
      });

      if (
        !isCurrentOperation(id) ||
        !mfaChallenge.isGenerationCurrent(generation)
      ) {
        return;
      }

      applyAuthenticatedUser(authenticatedUser);
    },
    [
      mfaChallenge,
      isCurrentOperation,
      clearMfaChallenge,
      applyAuthenticatedUser,
    ],
  );

  const logout = useCallback(async () => {
    if (logoutInProgress.current) {
      return;
    }

    clearMfaChallenge();
    logoutInProgress.current = true;
    const id = ++operationId.current;

    try {
      await authService.logout();

      if (isCurrentOperation(id)) {
        endSessionAcrossTabs();
      }
    } catch (error) {
      if (isUnauthorized(error)) {
        // Backend already considers the session invalid.
        if (isCurrentOperation(id)) {
          endSessionAcrossTabs();
        }

        return;
      }

      // Other failures do not confirm server-side logout.
      throw error;
    } finally {
      logoutInProgress.current = false;
    }
  }, [isCurrentOperation, endSessionAcrossTabs, clearMfaChallenge]);

  return useMemo(
    () => ({
      user,
      status,
      login,
      loginWithPasskey,
      logout,
      refreshSession,
      mfaPending,
      mfaExpiresAt,
      completeMfa,
      cancelMfa,
    }),
    [user, status, login, loginWithPasskey, logout, refreshSession, mfaPending, mfaExpiresAt, completeMfa, cancelMfa],
  );
}
