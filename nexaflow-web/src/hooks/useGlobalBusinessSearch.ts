import { useEffect, useState } from "react";

import { globalSearchService } from "../services/globalSearchService";
import type { GlobalSearchResult } from "../utils/globalSearch";

const paths = {
  Customers: "/customers",
  Inventory: "/inventory",
  Tasks: "/tasks",
} as const;

interface SearchState {
  query: string;
  scope: string;
  results: GlobalSearchResult[];
  loading: boolean;
  error: string;
}

export default function useGlobalBusinessSearch(
  query: string,
  scope: string,
  enabled: boolean,
) {
  const term = query.trim();

  const [state, setState] = useState<SearchState>({
    query: "",
    scope: "",
    results: [],
    loading: false,
    error: "",
  });

  const [requestIdentity, setRequestIdentity] = useState({
    term,
    scope,
    enabled,
  });

  if (
    requestIdentity.term !== term ||
    requestIdentity.scope !== scope ||
    requestIdentity.enabled !== enabled
  ) {
    setRequestIdentity({ term, scope, enabled });

    setState({
      query: term,
      scope,
      results: [],
      loading: Boolean(term && enabled),
      error: "",
    });
  }

  useEffect(() => {
    if (!term || !enabled) return;

    const controller = new AbortController();

    const timer = window.setTimeout(async () => {
      setState({
        query: term,
        scope,
        results: [],
        loading: true,
        error: "",
      });

      try {
        const records = await globalSearchService.search(
          term,
          controller.signal,
        );

        if (controller.signal.aborted) return;

        const results: GlobalSearchResult[] = records.map(
          (record) => ({
            id: String(record.id),
            title: record.title,
            description: record.description,
            category: record.category,
            path: `${paths[record.category]}?record=${encodeURIComponent(String(record.id))}`,
            serverScore: record.score,
          }),
        );

        setState({
          query: term,
          scope,
          results,
          loading: false,
          error: "",
        });
      } catch {
        if (controller.signal.aborted) return;

        setState({
          query: term,
          scope,
          results: [],
          loading: false,
          error: "Unable to search business records. Please try again.",
        });
      }
    }, 250);

    return () => {
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [term, scope, enabled]);

  if (!term || !enabled) {
    return {
      results: [],
      loading: false,
      error: "",
    };
  }

  if (state.query !== term || state.scope !== scope) {
    return {
      results: [],
      loading: true,
      error: "",
    };
  }

  return state;
}
