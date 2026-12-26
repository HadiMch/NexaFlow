import {
  rememberAccountSelection,
  forgetAccountSelection,
} from "../services/accountSelectionHistory";

import {
  getLogoutFallbackSessions,
} from "../services/accountLogoutFallback";

import {
  beginAccountAddition,
  getPreviousAccountSession,
  clearAccountAddition,
} from "../services/accountAdditionSession";

import { accountPasskeyService } from "../services/accountPasskeyService";
import { createMfaChallengeSession } from "../services/mfaChallengeSession";
import { isMfaLoginChallenge } from "../utils/mfaValidation";

import {
  isValidAccountSessionId,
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
        rememberAccountSelection(currentUser.sessionId);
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
        rememberAccountSelection(currentUser.sessionId);
        setUser(currentUser);
        return currentUser;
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
      rememberAccountSelection(currentUser.sessionId);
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
      clearAccountAddition();
      rememberAccountSelection(authenticatedUser.sessionId);
      setUser(authenticatedUser);
      setStatus("authenticated");
    },
    [clearMfaChallenge],
  );

  const restoreRememberedSession = useCallback(
    async (sessionId: string) => {
      if (!isValidAccountSessionId(sessionId)) {
        throw new Error("Invalid remembered account identifier.");
      }

      if (
        (status !== "anonymous" && status !== "authenticated") ||
        mfaPending ||
        logoutInProgress.current
      ) {
        throw new Error("Remembered account restoration is unavailable.");
      }

      const id = ++operationId.current;

      clearMfaChallenge();
      invalidateSessionGeneration();
      resetSessionExpiration();
      setUser(null);
      setStatus("loading");

      selectAccountSession(sessionId);
      clearCsrfToken();
      clearWorkspace();

      try {
        const authenticatedUser = await authService.getCurrentUser();

        if (!isCurrentOperation(id)) {
          return;
        }

        if (authenticatedUser.sessionId !== sessionId) {
          throw new Error("Unexpected remembered account session.");
        }

        applyAuthenticatedUser(authenticatedUser);
      } catch (error) {
        if (isCurrentOperation(id)) {
          invalidateLocalSession();
        }

        throw error;
      }
    },
    [
      status,
      mfaPending,
      clearMfaChallenge,
      isCurrentOperation,
      applyAuthenticatedUser,
      invalidateLocalSession,
    ],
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

  const beginExternalMfa = useCallback(async () => {
    if (status !== "anonymous" ||
        logoutInProgress.current ||
        mfaChallenge.read() !== null) {
      throw new Error("External MFA is unavailable.");
    }

    const id = ++operationId.current;

    clearMfaChallenge();

    const response = await authService.getExternalMfaChallenge();

    if (!isCurrentOperation(id)) {
      return;
    }

    if (!mfaChallenge.capture(response)) {
      throw new Error("External MFA challenge is unavailable.");
    }

    invalidateSessionGeneration();
    resetSessionExpiration();
    clearAccountSession();
    clearCsrfToken();
    clearWorkspace();

    setUser(null);
    setMfaPending(true);
    setMfaExpiresAt(response.expiresAt);
    setStatus("anonymous");
  }, [status, clearMfaChallenge, mfaChallenge, isCurrentOperation]);

  const loginWithPasskey = useCallback(
    async (rememberMe = false) => {
      const id = ++operationId.current;

      clearMfaChallenge();

      const authenticatedUser =
        rememberMe
          ? await accountPasskeyService.authenticate(true)
          : await accountPasskeyService.authenticate();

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

  const beginAddAccount = useCallback(() => {
    if (
      status !== "authenticated" || !user ||
      mfaPending ||
      logoutInProgress.current
    ) {
      throw new Error("Adding another account is unavailable.");
    }

    beginAccountAddition(user.sessionId);
    invalidateLocalSession();
    resetSessionExpiration();
  }, [status, user, mfaPending, invalidateLocalSession]);

  const cancelAddAccount = useCallback(async () => {
    if (
      status !== "anonymous" ||
      mfaPending ||
      logoutInProgress.current
    ) {
      throw new Error("Account restoration is unavailable.");
    }

    const previousSessionId = getPreviousAccountSession();

    if (!previousSessionId) {
      throw new Error("No previous account is available.");
    }

    clearAccountAddition();

    await restoreRememberedSession(previousSessionId);
  }, [status, mfaPending, restoreRememberedSession]);

  const logout = useCallback(async () => {
    if (logoutInProgress.current) return;

    clearAccountAddition();
    clearMfaChallenge();

    logoutInProgress.current = true;

    const id = ++operationId.current;
    const signedOutSessionId = user?.sessionId;

    try {
      try {
        await authService.logout();
      } catch (error) {
        if (!isUnauthorized(error)) throw error;
      }

      if (!isCurrentOperation(id)) return;

      if (signedOutSessionId) {
        forgetAccountSelection(signedOutSessionId);
      }

      invalidateSessionGeneration();
      clearAccountSession();
      clearCsrfToken();
      clearWorkspace();

      setUser(null);
      setStatus("loading");

      broadcastSessionEnd();

      if (signedOutSessionId) {
        try {
          resetSessionExpiration();

          const candidates = await getLogoutFallbackSessions(
            signedOutSessionId,
          );

          if (!isCurrentOperation(id)) return;

          for (const sessionId of candidates) {
            selectAccountSession(sessionId);
            clearCsrfToken();
            clearWorkspace();

            try {
              const restored = await authService.getCurrentUser();

              if (!isCurrentOperation(id)) return;

              if (restored.sessionId !== sessionId) {
                throw new Error("Unexpected account session.");
              }

              applyAuthenticatedUser(restored);
              return;
            } catch {
              if (!isCurrentOperation(id)) return;

              forgetAccountSelection(sessionId);
              clearAccountSession();
              clearCsrfToken();
              clearWorkspace();
            }
          }
        } catch {
          // Logout succeeded; restoration is optional.
        }
      }

      if (isCurrentOperation(id)) {
        invalidateLocalSession();
      }
    } finally {
      logoutInProgress.current = false;
    }
  }, [
    user,
    isCurrentOperation,
    clearMfaChallenge,
    invalidateLocalSession,
    applyAuthenticatedUser,
  ]);

  return useMemo(
    () => ({
      user,
      status,
      login,
      loginWithPasskey,
      restoreRememberedSession,
      beginAddAccount,
      cancelAddAccount,
      logout,
      refreshSession,
      mfaPending,
      mfaExpiresAt,
      beginExternalMfa,
      completeMfa,
      cancelMfa,
    }),
    [user, status, login, loginWithPasskey, restoreRememberedSession, beginAddAccount, cancelAddAccount, logout, refreshSession, mfaPending, mfaExpiresAt, beginExternalMfa, completeMfa, cancelMfa],
  );
}
