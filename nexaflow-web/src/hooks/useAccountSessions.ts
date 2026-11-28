import { useCallback, useEffect, useRef, useState } from "react";
import axios from "axios";

import { accountSessionService } from "../services/accountSessionService";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import type { AccountSession } from "../types/accountSession";

export type SessionAction =
  | { type: "single"; session: AccountSession }
  | { type: "others" };

export default function useAccountSessions() {
  const [sessions, setSessions] = useState<AccountSession[]>([]);
  const [loading, setLoading] = useState(true);
  const [loaded, setLoaded] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [action, setAction] = useState<SessionAction | null>(null);

  const active = useRef(false);
  const savingRef = useRef(false);
  const actionGeneration = useRef<number | null>(null);
  const listGeneration = useRef<number | null>(null);
  const requestId = useRef(0);
  const controller = useRef<AbortController | null>(null);

  const loadSessions = useCallback(async () => {
    if (!active.current) return;

    controller.current?.abort();

    const abort = new AbortController();
    controller.current = abort;

    const id = ++requestId.current;
    const generation = captureSessionGeneration();

    try {
      const result = await accountSessionService.list(abort.signal);

      if (
        active.current &&
        id === requestId.current &&
        isCurrentSessionGeneration(generation)
      ) {
        listGeneration.current = generation;
        setSessions(result);
        setLoaded(true);
      }
    } catch (requestError) {
      if (
        !axios.isCancel(requestError) &&
        active.current &&
        id === requestId.current &&
        isCurrentSessionGeneration(generation)
      ) {
        listGeneration.current = null;
        setSessions([]);
        setLoaded(false);
        setError("Unable to load your sessions. Please try again.");
      }
    } finally {
      if (
        active.current &&
        id === requestId.current &&
        isCurrentSessionGeneration(generation)
      ) {
        setLoading(false);
      }
    }
  }, []);

  const reload = useCallback(async () => {
    if (!active.current) return;

    setLoading(true);
    setError("");

    await loadSessions();
  }, [loadSessions]);

  useEffect(() => {
    active.current = true;

    let cancelled = false;

    queueMicrotask(() => {
      if (!cancelled && active.current) {
        void loadSessions();
      }
    });

    return () => {
      cancelled = true;
      active.current = false;
      requestId.current += 1;
      controller.current?.abort();
    };
  }, [loadSessions]);

  function requestAction(next: SessionAction) {
    if (savingRef.current || loading || !loaded) return;

    if (
      listGeneration.current === null ||
      !isCurrentSessionGeneration(listGeneration.current)
    ) {
      return;
    }

    setError("");
    setSuccess("");
    actionGeneration.current = listGeneration.current;
    setAction(next);
  }

  function cancelAction() {
    if (!savingRef.current) {
      setAction(null);
    }
  }

  async function confirmAction() {
    if (!action || savingRef.current || !loaded || loading) return;

    if (
      actionGeneration.current === null ||
      !isCurrentSessionGeneration(actionGeneration.current)
    ) {
      actionGeneration.current = null;
      setAction(null);
      return;
    }

    savingRef.current = true;

    const selected = action;
    const generation = captureSessionGeneration();

    setSaving(true);
    setError("");
    setSuccess("");

    function isCurrent() {
      return (
        active.current &&
        isCurrentSessionGeneration(generation)
      );
    }

    try {
      if (selected.type === "single") {
        await accountSessionService.revoke(selected.session);
      } else {
        await accountSessionService.revokeOthers();
      }

      if (!isCurrent()) return;

      setAction(null);

      setSuccess(
        selected.type === "others"
          ? "All other sessions have been signed out."
          : "The selected session has been revoked.",
      );

      await reload();
    } catch (requestError) {
      if (!isCurrent() || axios.isCancel(requestError)) return;

      setAction(null);

      await reload();

      if (isCurrent()) {
        setError(
          "Unable to confirm session revocation. Review your sessions and try again.",
        );
      }
    } finally {
      savingRef.current = false;

      if (isCurrent()) {
        setSaving(false);
      }
    }
  }

  return {
    sessions,
    loading,
    loaded,
    saving,
    error,
    success,
    action,
    reload,
    requestAction,
    cancelAction,
    confirmAction,
  };
}
