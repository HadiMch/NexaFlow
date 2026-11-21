
import axios from "axios";
import { useCallback, useRef, type RefObject } from "react";
import { authService } from "../services/authService";

interface PendingSessionVerification {
  operationId: number;
  promise: Promise<void>;
}

interface SessionVerificationOptions {
  operationId: RefObject<number>;
  invalidateLocalSession: () => void;
}

function isUnauthorized(error: unknown): boolean {
  return axios.isAxiosError(error) && error.response?.status === 401;
}

export default function useSessionVerification({
  operationId,
  invalidateLocalSession,
}: SessionVerificationOptions) {
  const pendingVerification = useRef<PendingSessionVerification | null>(null);

  const verifyBroadcastSession = useCallback(() => {
    const currentOperation = operationId.current;
    const pending = pendingVerification.current;

    // Deduplicate concurrent checks for the same operation.
    if (pending?.operationId === currentOperation) {
      return;
    }

    const promise = authService
      .getCurrentUser()
      .then(() => {
        // The backend confirms the current session is valid.
        // No authentication state change is necessary.
      })
      .catch((error: unknown) => {
        // Ignore results belonging to an older operation.
        if (operationId.current !== currentOperation) {
          return;
        }

        if (isUnauthorized(error)) {
          // Server-confirmed session revocation.
          // The caller handles CSRF and workspace cleanup.
          invalidateLocalSession();
        }

        // Network and server errors are inconclusive.
      })
      .finally(() => {
        // An older verification cannot clear a newer guard.
        if (pendingVerification.current?.promise === promise) {
          pendingVerification.current = null;
        }
      });

    pendingVerification.current = {
      operationId: currentOperation,
      promise,
    };
  }, [operationId, invalidateLocalSession]);

  return verifyBroadcastSession;
}
