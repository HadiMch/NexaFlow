import { useEffect, useRef, useState } from "react";

import { accountRegistrationService } from "../services/accountRegistrationService";

import {
  clearRegistrationVerification,
  getRegistrationVerification,
  getRegistrationVerificationRevision,
} from "../services/accountRegistrationVerificationSession";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import {
  captureAccountSessionRevision,
} from "../services/apiSecurity/accountSessionSelection";

import {
  isValidRegistrationPassword,
} from "../utils/accountRegistrationValidation";

import {
  getAccountRegistrationError,
} from "../utils/accountRegistrationErrors";

export default function useRegistrationConfirmation() {
  const activeRequest = useRef<AbortController | null>(null);
  const completedRef = useRef(false);

  const [submitting, setSubmitting] = useState(false);
  const [completed, setCompleted] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    return () => {
      activeRequest.current?.abort();
      activeRequest.current = null;
    };
  }, []);

  async function submit(password: string): Promise<boolean> {
    if (
      activeRequest.current ||
      completedRef.current ||
      !isValidRegistrationPassword(password)
    ) {
      return false;
    }

    const verification = getRegistrationVerification();

    if (!verification) {
      setError("The verification link is unavailable or expired.");
      return false;
    }

    const controller = new AbortController();
    const revision = getRegistrationVerificationRevision();
    const generation = captureSessionGeneration();
    const sessionRevision = captureAccountSessionRevision();

    activeRequest.current = controller;

    function isCurrent(): boolean {
      return (
        !controller.signal.aborted &&
        activeRequest.current === controller &&
        revision === getRegistrationVerificationRevision() &&
        isCurrentSessionGeneration(generation) &&
        sessionRevision === captureAccountSessionRevision()
      );
    }

    setSubmitting(true);
    setError("");

    try {
      const response = await accountRegistrationService.confirm(
        {
          requestId: verification.requestId,
          token: verification.token,
          password,
        },
        controller.signal,
      );

      if (!isCurrent()) {
        return false;
      }

      if (response.requiresSignIn !== true) {
        setError("Unable to verify your account. Please try again.");
        return false;
      }

      completedRef.current = true;
      setCompleted(true);

      clearRegistrationVerification(verification);

      return true;
    } catch (requestError) {
      if (isCurrent()) {
        setError(
          getAccountRegistrationError(requestError, "confirm"),
        );
      }

      return false;
    } finally {
      if (activeRequest.current === controller) {
        activeRequest.current = null;
        setSubmitting(false);
      }
    }
  }

  return {
    submitting,
    completed,
    error,
    submit,
  };
}
