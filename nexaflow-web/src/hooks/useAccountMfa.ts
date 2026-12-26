import { useEffect, useRef, useState } from "react";

import { useAuth } from "../context/AuthContext";
import { accountMfaService } from "../services/accountMfaService";
import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
  notifySessionExpired,
} from "../services/apiSecurity/sessionEvents";

import type {
  MfaEnrollment,
  MfaManagementRequest,
  MfaStatus,
} from "../services/mfaTypes";

import { getMfaManagementError } from "../utils/mfaManagementErrors";

export default function useAccountMfa() {
  const { presentMfaRecoveryCodes } = useAuth();

  const [status, setStatus] = useState<MfaStatus | null>(null);
  const [enrollment, setEnrollment] = useState<MfaEnrollment | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const active = useRef(false);
  const pending = useRef(false);

  useEffect(() => {
    active.current = true;

    let cancelled = false;
    const generation = captureSessionGeneration();

    async function load() {
      try {
        const result = await accountMfaService.getStatus();

        if (!cancelled && isCurrentSessionGeneration(generation)) {
          setStatus(result);
        }
      } catch (requestError) {
        if (!cancelled && isCurrentSessionGeneration(generation)) {
          setError(getMfaManagementError(requestError));
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    void load();

    return () => {
      cancelled = true;
      active.current = false;
    };
  }, []);

  useEffect(() => {
    if (!enrollment) return;

    const remaining = Math.max(
      0,
      Date.parse(enrollment.expiresAt) - Date.now(),
    );

    const timer = window.setTimeout(() => {
      setEnrollment(null);
      setError("Authenticator setup expired. Please start again.");
    }, remaining);

    return () => window.clearTimeout(timer);
  }, [enrollment]);

  async function execute<T>(
    operation: () => Promise<T>,
    apply: (result: T) => void,
  ) {
    if (!active.current || pending.current) return;

    pending.current = true;

    const generation = captureSessionGeneration();

    setBusy(true);
    setError("");

    try {
      const result = await operation();

      if (
        active.current &&
        isCurrentSessionGeneration(generation)
      ) {
        apply(result);
      }
    } catch (requestError) {
      if (
        active.current &&
        isCurrentSessionGeneration(generation)
      ) {
        setError(getMfaManagementError(requestError));
      }
    } finally {
      pending.current = false;

      if (active.current) setBusy(false);
    }
  }

  async function enroll(password: string) {
    await execute(
      () => accountMfaService.enroll(password),
      setEnrollment,
    );
  }

  async function confirm(code: string) {
    if (!presentMfaRecoveryCodes) return;

    await execute(
      () => accountMfaService.confirm(code),
      (result) => {
        setEnrollment(null);
        presentMfaRecoveryCodes(result?.recoveryCodes ?? []);
      },
    );
  }

  async function disable(request: MfaManagementRequest) {
    await execute(
      () => accountMfaService.disable(request),
      () => notifySessionExpired(),
    );
  }

  async function regenerate(request: MfaManagementRequest) {
    if (!presentMfaRecoveryCodes) return;

    await execute(
      () => accountMfaService.regenerateRecoveryCodes(request),
      (result) => presentMfaRecoveryCodes(result?.recoveryCodes ?? []),
    );
  }

  function cancel() {
    if (pending.current) return;

    setEnrollment(null);
    setError("");
  }

  return {
    status,
    enrollment,
    loading,
    busy,
    error,
    enroll,
    confirm,
    disable,
    regenerate,
    cancel,
  };
}
