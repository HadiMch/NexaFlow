import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from "react";

import { aiConversationService } from "../../services/aiConversationService";

import type {
  AiConversationPage,
  AiConversationSummary,
} from "../../types/aiConversations";

import {
  mergeAiConversations,
} from "../../utils/ai/conversationHistory";

export function useAiConversationHistory(enabled: boolean) {
  const [items, setItems] = useState<AiConversationSummary[]>([]);
  const [search, setSearch] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [page, setPage] = useState<AiConversationPage | null>(null);
  const [revision, setRevision] = useState(0);

  const controllerRef = useRef<AbortController | null>(null);
  const requestVersion = useRef(0);
  const loadingRef = useRef(false);

  const cancel = useCallback(() => {
    requestVersion.current++;
    controllerRef.current?.abort();
    controllerRef.current = null;
    loadingRef.current = false;
  }, []);

  const load = useCallback(
    async (
      query: string,
      cursor?: {
        beforeUpdatedAt: string;
        beforeId: string;
      },
    ) => {
      if (!enabled || loadingRef.current) {
        return;
      }

      const controller = new AbortController();
      const version = ++requestVersion.current;

      controllerRef.current = controller;
      loadingRef.current = true;

      setLoading(true);
      setError("");

      const isCurrent = () =>
        !controller.signal.aborted &&
        version === requestVersion.current;

      try {
        const result = await aiConversationService.list(
          {
            search: query.trim() || undefined,
            limit: 30,
            ...cursor,
          },
          controller.signal,
        );

        if (!isCurrent()) {
          return;
        }

        setItems((previous) =>
          cursor
            ? mergeAiConversations(previous, result.items)
            : result.items,
        );

        setPage(result);
      } catch {
        if (isCurrent()) {
          setError("Conversation history could not be loaded.");
        }
      } finally {
        if (isCurrent()) {
          loadingRef.current = false;
          controllerRef.current = null;
          setLoading(false);
        }
      }
    },
    [enabled],
  );

  useEffect(() => {
    cancel();

    const timer = window.setTimeout(() => {
      setItems([]);
      setPage(null);
      setError("");
      setLoading(enabled);

      if (enabled) {
        void load(search);
      }
    }, enabled && search ? 250 : 0);

    return () => {
      window.clearTimeout(timer);
      cancel();
    };
  }, [enabled, search, revision, load, cancel]);

  const loadMore = useCallback(() => {
    if (
      !page?.hasMore ||
      !page.nextUpdatedAt ||
      !page.nextId
    ) {
      return;
    }

    void load(search, {
      beforeUpdatedAt: page.nextUpdatedAt,
      beforeId: page.nextId,
    });
  }, [page, search, load]);

  const refresh = useCallback(() => {
    setRevision((previous) => previous + 1);
  }, []);

  const updateSearch = useCallback((value: string) => {
    const normalized = value.slice(0, 160);

    if (normalized === search) {
      return;
    }

    cancel();
    setItems([]);
    setPage(null);
    setError("");
    setLoading(enabled);
    setSearch(normalized);
  }, [cancel, enabled, search]);

  return {
    items,
    search,
    setSearch: updateSearch,
    loading,
    error,
    hasMore: page?.hasMore ?? false,
    loadMore,
    refresh,
  };
}
