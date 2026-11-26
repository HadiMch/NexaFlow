import { useEffect, useRef, useState } from "react";
import axios from "axios";

import { accountEmailChangeService } from "../services/accountEmailChangeService";
import { validateEmailChange } from "../utils/emailChangeValidation";
import { getEmailChangeRequestError } from "../utils/emailChangeErrors";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

export default function useAccountEmailChange(currentEmail: string) {
  const [newEmail, setNewEmail] = useState("");
  const [currentPassword, setCurrentPassword] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [expiresAt, setExpiresAt] = useState<string | null>(null);
  const [requestedEmail, setRequestedEmail] = useState("");

  const activeRequest = useRef<AbortController | null>(null);

  const validation = validateEmailChange({
    currentEmail,
    newEmail,
    currentPassword,
  });

  const hasInput = Boolean(newEmail || currentPassword);

  useEffect(() => {
    return () => {
      const controller = activeRequest.current;

      activeRequest.current = null;
      controller?.abort();
    };
  }, []);

  function reset() {
    if (activeRequest.current) return;

    setNewEmail("");
    setCurrentPassword("");
    setError("");
    setExpiresAt(null);
    setRequestedEmail("");
  }

  async function requestEmailChange(): Promise<boolean> {
    if (activeRequest.current || !validation.isValid) {
      return false;
    }

    const controller = new AbortController();
    const generation = captureSessionGeneration();
    const targetEmail = validation.normalizedEmail;

    activeRequest.current = controller;

    setSaving(true);
    setError("");
    setExpiresAt(null);
    setRequestedEmail("");

    function isCurrentOperation(): boolean {
      return (
        activeRequest.current === controller &&
        !controller.signal.aborted &&
        isCurrentSessionGeneration(generation)
      );
    }

    try {
      const response =
        await accountEmailChangeService.requestEmailChange(
          {
            newEmail: targetEmail,
            currentPassword,
          },
          controller.signal,
        );

      if (!isCurrentOperation()) return false;

      setExpiresAt(response.expiresAt);
      setRequestedEmail(targetEmail);
      setNewEmail("");

      return true;
    } catch (requestError) {
      if (
        !isCurrentOperation() ||
        axios.isCancel(requestError)
      ) {
        return false;
      }

      setError(getEmailChangeRequestError(requestError));

      return false;
    } finally {
      if (activeRequest.current === controller) {
        activeRequest.current = null;

        setCurrentPassword("");
        setSaving(false);
      }
    }
  }

  return {
    newEmail,
    setNewEmail,
    currentPassword,
    setCurrentPassword,
    saving,
    error,
    expiresAt,
    requestedEmail,
    validation,
    hasInput,
    reset,
    requestEmailChange,
  };
}
