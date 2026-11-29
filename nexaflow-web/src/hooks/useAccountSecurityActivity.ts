import { useEffect, useState } from "react";
import axios from "axios";

import {
  accountSecurityActivityService,
} from "../services/accountSecurityActivityService";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
} from "../services/apiSecurity/sessionEvents";

import type {
  AccountSecurityEventPage,
} from "../types/accountSecurityActivity";

interface ActivityResult {
  data: AccountSecurityEventPage | null;
  error: string;
  generation: number;
  requestKey: string;
}

export default function useAccountSecurityActivity() {
  const [page, setPage] = useState(1);
  const [revision, setRevision] = useState(0);
  const [result, setResult] = useState<ActivityResult | null>(null);

  const generation = captureSessionGeneration();
  const requestKey = `${generation}:${page}:${revision}`;

  useEffect(() => {
    const controller = new AbortController();

    function isCurrent() {
      return (
        !controller.signal.aborted &&
        isCurrentSessionGeneration(generation)
      );
    }

    async function load() {
      try {
        const data = await accountSecurityActivityService.list(
          page,
          20,
          controller.signal,
        );

        if (isCurrent()) {
          setResult({
            data,
            error: "",
            generation,
            requestKey,
          });
        }
      } catch (error) {
        if (!isCurrent() || axios.isCancel(error)) return;

        setResult({
          data: null,
          error: "Unable to load your security activity. Please try again.",
          generation,
          requestKey,
        });
      }
    }

    void load();

    return () => controller.abort();
  }, [generation, page, requestKey]);

  const current =
    result?.generation === generation &&
    result.requestKey === requestKey
      ? result
      : null;

  const data = current?.data ?? null;
  const loading = current === null;

  function refresh() {
    setPage(1);
    setRevision((value) => value + 1);
  }

  function nextPage() {
    if (!loading && data?.hasMore && page < 100) {
      setPage((value) => Math.min(value + 1, 100));
    }
  }

  function previousPage() {
    if (!loading && page > 1) {
      setPage((value) => Math.max(1, value - 1));
    }
  }

  return {
    items: data?.items ?? [],
    loading,
    loaded: data !== null,
    error: current?.error ?? "",
    page,
    hasMore: data?.hasMore ?? false,
    refresh,
    nextPage,
    previousPage,
  };
}
