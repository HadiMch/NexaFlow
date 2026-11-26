import { useEffect, useRef, useState, useSyncExternalStore } from "react";
import axios from "axios";

import { useAuth } from "../context/AuthContext";

import { accountEmailChangeService } from "../services/accountEmailChangeService";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import {
  getEmailChangeVerification,
  subscribeToEmailChangeVerification,
  getEmailChangeVerificationRevision,
  clearEmailChangeVerification,
} from "../services/emailChangeVerificationSession";

import {
  getEmailChangeConfirmationError,
} from "../utils/emailChangeErrors";

function currentVerificationMatches(
  expected: NonNullable<ReturnType<typeof getEmailChangeVerification>>,
): boolean {
  const current = getEmailChangeVerification();

  return (
    current?.requestId === expected.requestId &&
    current?.token === expected.token
  );
}

export default function useEmailChangeConfirmation() {
  const { status, user } = useAuth();

  useSyncExternalStore(
    subscribeToEmailChangeVerification,
    getEmailChangeVerificationRevision,
    getEmailChangeVerificationRevision,
  );

  const [verification, setVerification] = useState(
    getEmailChangeVerification,
  );

  const [confirming, setConfirming] = useState(false);
  const [completed, setCompleted] = useState(false);
  const [error, setError] = useState("");

  const pending = useRef(false);
  const mounted = useRef(false);

  useEffect(() => {
    mounted.current = true;

    return () => {
      mounted.current = false;
    };
  }, []);

  async function confirm(): Promise<boolean> {
    if (
      pending.current ||
      !verification ||
      status !== "authenticated" ||
      !user ||
      completed
    ) {
      return false;
    }

    const currentVerification = getEmailChangeVerification();

    if (
      currentVerification?.requestId !== verification.requestId ||
      currentVerification?.token !== verification.token
    ) {
      setVerification(null);

      setError(
        "The verification link is no longer available.",
      );

      return false;
    }

    pending.current = true;

    const generation = captureSessionGeneration();

    let accepted = false;

    setConfirming(true);
    setError("");

    function onConfirmed() {
      if (!isCurrentSessionGeneration(generation)) {
        return;
      }

      accepted = true;

      clearEmailChangeVerification(verification!);

      if (mounted.current) {
        setVerification(null);
        setCompleted(true);
      }
    }

    try {
      const result =
        await accountEmailChangeService.confirmEmailChange(
          {
            requestId: verification.requestId,
            token: verification.token,
          },
          onConfirmed,
        );

      if (
        !result.requiresReauthentication &&
        mounted.current &&
        isCurrentSessionGeneration(generation)
      ) {
        setError(
          "Unable to verify the confirmation result. Check your account before retrying.",
        );
      }

      return accepted;
    } catch (requestError) {
      if (
        mounted.current &&
        isCurrentSessionGeneration(generation) &&
        !axios.isCancel(requestError)
      ) {
        setError(
          getEmailChangeConfirmationError(requestError),
        );
      }

      return false;
    } finally {
      pending.current = false;

      if (mounted.current) {
        setConfirming(false);
      }
    }
  }

  function discard() {
    if (pending.current) return;

    if (verification) {
      clearEmailChangeVerification(verification);
    }

    setVerification(null);
    setError("");
  }

  return {
    hasVerification:
      verification !== null &&
      currentVerificationMatches(verification),
    confirming,
    completed,
    error,
    confirm,
    discard,
  };
}
