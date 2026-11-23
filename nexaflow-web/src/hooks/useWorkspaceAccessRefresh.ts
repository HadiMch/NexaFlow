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

    return onWorkspaceAccessDenied(() => {
      const currentOperation = operationId.current;

      // Only deduplicate requests belonging to the same
      // authentication operation.
      if (pendingRefresh.current?.operationId === currentOperation) {
        return;
      }

      const promise = authService
        .getCurrentUser()
        .then((currentUser) => {
          // Never apply a response from an older session.
          if (operationId.current !== currentOperation) {
            return;
          }

          initializeWorkspace(currentUser);
          setUser(currentUser);
        })
        .catch((error: unknown) => {
          if (operationId.current !== currentOperation) {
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
          if (pendingRefresh.current?.promise === promise) {
            pendingRefresh.current = null;
          }
        });

      pendingRefresh.current = {
        operationId: currentOperation,
        promise,
      };
    });
  }, [operationId, status, user, setUser, endSessionAcrossTabs]);
}
