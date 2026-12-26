import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from "react";

import { aiConversationService } from "../../services/aiConversationService";
import type { AiConversationDetail } from "../../types/aiConversations";

export function useAiConversationSelection(
  onHistoryChanged: () => void,
) {
  const [conversation, setConversation] =
    useState<AiConversationDetail | null>(null);

  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const operation = useRef<AbortController | null>(null);

  const cancel = useCallback(() => {
    operation.current?.abort();
    operation.current = null;
  }, []);

  useEffect(() => {
    return cancel;
  }, [cancel]);

  const execute = useCallback(
    async <T,>(
      action: (signal: AbortSignal) => Promise<T>,
      failureMessage: string,
    ) => {
      cancel();

      const controller = new AbortController();

      operation.current = controller;
      setBusy(true);
      setError("");

      try {
        const result = await action(controller.signal);

        return controller.signal.aborted
          ? undefined
          : result;
      } catch {
        if (!controller.signal.aborted) {
          setError(failureMessage);
        }
      } finally {
        if (operation.current === controller) {
          operation.current = null;
          setBusy(false);
        }
      }
    },
    [cancel],
  );

  const select = useCallback(
    (id: string) => execute(async (signal) => {
      const detail = await aiConversationService.get(id, signal);

      if (!signal.aborted) {
        setConversation(detail);
      }
    }, "This conversation could not be opened."),
    [execute],
  );

  const create = useCallback(
    () => execute(async (signal) => {
      const created = await aiConversationService.create(signal);

      if (!signal.aborted) {
        setConversation({
          id: created.id,
          title: created.title,
          createdAt: created.createdAt,
          updatedAt: created.updatedAt,
          messages: [],
        });

        onHistoryChanged();
        return created;
      }
    }, "A new conversation could not be created."),
    [execute, onHistoryChanged],
  );

  const rename = useCallback(
    (id: string, title: string) => execute(async (signal) => {
      const normalized = title.trim();

      if (!normalized || normalized.length > 160) {
        throw new Error("Invalid title.");
      }

      await aiConversationService.rename(
        id, normalized, signal,
      );

      if (!signal.aborted) {
        setConversation((previous) =>
          previous?.id === id
            ? { ...previous, title: normalized }
            : previous,
        );

        onHistoryChanged();
      }
    }, "The conversation could not be renamed."),
    [execute, onHistoryChanged],
  );

  const remove = useCallback(
    (id: string) => execute(async (signal) => {
      await aiConversationService.remove(id, signal);

      if (!signal.aborted) {
        setConversation((previous) =>
          previous?.id === id ? null : previous,
        );

        onHistoryChanged();
      }
    }, "The conversation could not be deleted."),
    [execute, onHistoryChanged],
  );

  const clear = useCallback(() => {
    cancel();
    setConversation(null);
    setError("");
    setBusy(false);
  }, [cancel]);

  return {
    conversation,
    setConversation,
    busy,
    error,
    select,
    create,
    rename,
    remove,
    clear,
  };
}
