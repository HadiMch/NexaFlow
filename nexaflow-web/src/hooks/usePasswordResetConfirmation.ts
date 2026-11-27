import { useEffect, useRef, useState } from "react";

import type {
  PasswordResetVerification,
} from "../types/passwordRecovery";

import { passwordRecoveryService } from "../services/passwordRecoveryService";

import {
  getPasswordResetVerificationRevision,
} from "../services/passwordResetVerificationSession";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import {
  validatePasswordReset,
} from "../utils/passwordResetValidation";

import {
  getPasswordResetConfirmationError,
} from "../utils/passwordRecoveryErrors";

export default function usePasswordResetConfirmation(
  verification: PasswordResetVerification,
  onCompleted: (generation: number) => void,
) {
  const [newPassword, setNewPassword] = useState("");
  const [confirmNewPassword, setConfirmNewPassword] = useState("");

  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState("");

  const activeRequest = useRef<AbortController | null>(null);

  useEffect(() => {
    return () => {
      activeRequest.current?.abort();
      activeRequest.current = null;
    };
  }, []);

  const validation = validatePasswordReset({
    newPassword,
    confirmNewPassword,
  });

  async function submit(): Promise<void> {
    if (activeRequest.current || !validation.isValid) return;

    const controller = new AbortController();
    activeRequest.current = controller;

    const revision = getPasswordResetVerificationRevision();
    const generation = captureSessionGeneration();

    setSubmitting(true);
    setError("");

    try {
      await passwordRecoveryService.confirmPasswordReset(
        {
          requestId: verification.requestId,
          token: verification.token,
          newPassword,
          confirmNewPassword,
        },
        controller.signal,
      );

      if (
        !controller.signal.aborted &&
        revision === getPasswordResetVerificationRevision() &&
        isCurrentSessionGeneration(generation)
      ) {
        onCompleted(generation);
      }
    } catch (requestError) {
      if (!controller.signal.aborted) {
        setError(getPasswordResetConfirmationError(requestError));
      }
    } finally {
      if (activeRequest.current === controller) {
        activeRequest.current = null;
        setNewPassword("");
        setConfirmNewPassword("");
        setSubmitting(false);
      }
    }
  }

  return {
    newPassword,
    setNewPassword,
    confirmNewPassword,
    setConfirmNewPassword,
    submitting,
    error,
    validation,
    submit,
  };
}
