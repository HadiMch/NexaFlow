import {
  captureAccountSessionRevision,
} from "../services/apiSecurity/accountSessionSelection";

import {
  subscribeToOwnershipChanges,
} from "../services/workspaceOwnershipBroadcast";
import axios from "axios";
import { useEffect, useRef, type RefObject } from "react";

import { authService, type AuthenticatedUser } from "../services/authService";
import { onWorkspaceAccessDenied } from "../services/apiSecurity/workspaceAccessEvents";
import { initializeWorkspace } from "../services/workspaceSelection";
import type { AuthStatus } from "../context/AuthContext";

interface WorkspaceAccessRefreshOptions {
  operationId: RefObject<number>;
  status: AuthStatus;
  user: AuthenticatedUser | null;
  setUser: (user: AuthenticatedUser | null) => void;
  endSessionAcrossTabs: () => void;
}

interface PendingWorkspaceRefresh {
  operationId: number;
  promise: Promise<void>;
  accountRevision: number;
  refreshRequested: boolean;
}

export default function useWorkspaceAccessRefresh({
  operationId,
  status,
  user,
  setUser,
  endSessionAcrossTabs,
}: WorkspaceAccessRefreshOptions): void {
  const pendingRefresh = useRef<PendingWorkspaceRefresh | null>(null);

  useEffect(() => {
    if (status !== "authenticated" || user === null) {
      return;
    }

    function refreshPermissions() {
      const currentOperation = operationId.current;
      const accountRevision = captureAccountSessionRevision();

      // Only deduplicate requests belonging to the same
      // authentication operation.
      if (
        pendingRefresh.current?.operationId === currentOperation &&
        pendingRefresh.current.accountRevision === accountRevision
      ) {
        pendingRefresh.current.refreshRequested = true;
        return;
      }

      const promise = authService
        .getCurrentUser()
        .then((currentUser) => {
          // Never apply a response from an older session.
          if (
            operationId.current !== currentOperation ||
            accountRevision !== captureAccountSessionRevision()
          ) {
            return;
          }

          if (
            currentUser.id !== user?.id ||
            currentUser.sessionId !== user?.sessionId ||
            accountRevision !== captureAccountSessionRevision()
          ) {
            return;
          }

          initializeWorkspace(currentUser);
          setUser(currentUser);
        })
        .catch((error: unknown) => {
          if (
            operationId.current !== currentOperation ||
            accountRevision !== captureAccountSessionRevision()
          ) {
            return;
          }

          if (
            axios.isAxiosError(error) &&
            error.response?.status === 401
          ) {
            endSessionAcrossTabs();
          }

          // Other failures do not prove session revocation.
        })
        .finally(() => {
          const pending = pendingRefresh.current;

          if (pending?.promise !== promise) return;

          pendingRefresh.current = null;

          if (
            pending.refreshRequested &&
            operationId.current === currentOperation &&
            accountRevision === captureAccountSessionRevision()
          ) {
            refreshPermissions();
          }
        });

      pendingRefresh.current = {
        operationId: currentOperation,
        promise,
        accountRevision,
        refreshRequested: false,
      };
    }

    const unsubscribeDenied =
      onWorkspaceAccessDenied(refreshPermissions);

    const unsubscribeOwnership =
      subscribeToOwnershipChanges(refreshPermissions);

    return () => {
      unsubscribeDenied();
      unsubscribeOwnership();
    };
  }, [operationId, status, user, setUser, endSessionAcrossTabs]);
}
