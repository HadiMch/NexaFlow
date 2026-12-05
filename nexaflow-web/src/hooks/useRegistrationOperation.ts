import { useEffect, useRef, useState } from "react";

import {
  getAccountRegistrationError,
} from "../utils/accountRegistrationErrors";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import {
  captureAccountSessionRevision,
} from "../services/apiSecurity/accountSessionSelection";

type Operation = "register" | "confirm" | "resend";

export default function useRegistrationOperation<TRequest, TResponse>(
  operation: Operation,
  execute: (
    request: TRequest,
    signal: AbortSignal,
  ) => Promise<TResponse>,
) {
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

  async function submit(request: TRequest): Promise<boolean> {
    if (activeRequest.current || completedRef.current) {
      return false;
    }

    const controller = new AbortController();
    const generation = captureSessionGeneration();
    const revision = captureAccountSessionRevision();

    activeRequest.current = controller;

    function isCurrent(): boolean {
      return (
        !controller.signal.aborted &&
        activeRequest.current === controller &&
        isCurrentSessionGeneration(generation) &&
        captureAccountSessionRevision() === revision
      );
    }

    setSubmitting(true);
    setError("");

    try {
      await execute(request, controller.signal);

      if (!isCurrent()) {
        return false;
      }

      completedRef.current = true;
      setCompleted(true);

      return true;
    } catch (requestError) {
      if (isCurrent()) {
        setError(
          getAccountRegistrationError(requestError, operation),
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

  function reset(): void {
    activeRequest.current?.abort();
    activeRequest.current = null;
    completedRef.current = false;

    setSubmitting(false);
    setCompleted(false);
    setError("");
  }

  return {
    submitting,
    completed,
    error,
    submit,
    reset,
  };
}
