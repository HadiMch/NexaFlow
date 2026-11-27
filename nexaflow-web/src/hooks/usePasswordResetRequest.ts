import { useEffect, useRef, useState } from "react";

import { passwordRecoveryService } from "../services/passwordRecoveryService";

import {
  getPasswordResetRequestError,
} from "../utils/passwordRecoveryErrors";

export default function usePasswordResetRequest() {
  const [email, setEmail] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [completed, setCompleted] = useState(false);
  const [error, setError] = useState("");

  const activeRequest = useRef<AbortController | null>(null);

  useEffect(() => {
    return () => {
      activeRequest.current?.abort();
      activeRequest.current = null;
    };
  }, []);

  const normalizedEmail = email.trim();

  const isValid =
    normalizedEmail.length > 0 &&
    normalizedEmail.length <= 254 &&
    /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail) &&
    !Array.from(email).some((character) => {
      const code = character.charCodeAt(0);
      return code <= 31 || (code >= 127 && code <= 159);
    });

  async function submit(): Promise<void> {
    if (activeRequest.current || completed || !isValid) return;

    const controller = new AbortController();
    activeRequest.current = controller;

    setSubmitting(true);
    setError("");

    try {
      await passwordRecoveryService.requestPasswordReset(
        { email: normalizedEmail },
        controller.signal,
      );

      if (!controller.signal.aborted) {
        setEmail("");
        setCompleted(true);
      }
    } catch (requestError) {
      if (!controller.signal.aborted) {
        setError(getPasswordResetRequestError(requestError));
      }
    } finally {
      if (activeRequest.current === controller) {
        activeRequest.current = null;
        setSubmitting(false);
      }
    }
  }

  return {
    email,
    setEmail,
    submitting,
    completed,
    error,
    isValid,
    submit,
  };
}
