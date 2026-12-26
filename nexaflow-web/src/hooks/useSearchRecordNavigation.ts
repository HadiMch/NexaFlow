import { useEffect, useRef } from "react";
import { useSearchParams } from "react-router";

import { useAuth } from "../context/AuthContext";
import useSessionGeneration from "./useSessionGeneration";
import { getWorkspaceId } from "../services/workspaceSelection";
import { useToast } from "./useToast";

interface SearchRecordOptions<T> {
  loadRecord: (id: number, signal: AbortSignal) => Promise<T>;
  openRecord: (record: T) => void;
  blocked: boolean;
}

export default function useSearchRecordNavigation<T>({
  loadRecord,
  openRecord,
  blocked,
}: SearchRecordOptions<T>) {
  const [params, setParams] = useSearchParams();
  const { showToast } = useToast();
  const { user } = useAuth();
  const generation = useSessionGeneration();

  const scope = `${user?.id ?? ""}:${user?.sessionId ?? ""}:${generation}:${getWorkspaceId() ?? ""}`;

  const record = params.get("record");

  const callbacks = useRef({
    loadRecord,
    openRecord,
    showToast,
  });

  useEffect(() => {
    callbacks.current = {
      loadRecord,
      openRecord,
      showToast,
    };
  }, [loadRecord, openRecord, showToast]);

  useEffect(() => {
    if (record === null || blocked || !user) return;

    const controller = new AbortController();

    function consumeRecord() {
      setParams((current) => {
        const next = new URLSearchParams(current);

        if (next.get("record") === record) {
          next.delete("record");
        }

        return next;
      }, { replace: true });
    }

    const id = Number(record);

    if (
      !/^[1-9]\d*$/.test(record) ||
      !Number.isSafeInteger(id) ||
      id > 2147483647
    ) {
      consumeRecord();
      return;
    }

    async function load() {
      try {
        const result = await callbacks.current.loadRecord(
          id,
          controller.signal,
        );

        if (controller.signal.aborted) return;

        callbacks.current.openRecord(result);
        consumeRecord();
      } catch {
        if (controller.signal.aborted) return;

        callbacks.current.showToast(
          "This record is no longer available.",
          "error",
        );

        consumeRecord();
      }
    }

    void load();

    return () => controller.abort();
  }, [record, blocked, scope, user, setParams]);
}
