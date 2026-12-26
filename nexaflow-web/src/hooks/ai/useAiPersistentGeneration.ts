import { prepareAiRegeneration } from "../../utils/ai/prepareAiRegeneration";
import type { AiConversationMessage } from "../../types/aiConversations";
import { AiStreamingError } from "../../types/aiStreaming";
import { getAiStreamingErrorMessage } from "../../utils/ai/getAiStreamingErrorMessage";
import { sendAiStreamingMessage } from "../../services/aiStreamingService";
import {
  useCallback,
  useEffect,
  useRef,
  useState,
} from "react";

import { aiConversationService } from "../../services/aiConversationService";

import type {
  AiConversationSendRequest,
  AiConversationTurn,
} from "../../types/aiConversations";

interface PendingRequest {
  conversationId: string;
  request: AiConversationSendRequest;
}

export function useAiPersistentGeneration(
  onCompleted: (turn: AiConversationTurn) => void,
  streamingEnabled = false,
) {
  const [sending, setSending] = useState(false);
  const [streamedContent, setStreamedContent] = useState("");
  const [error, setError] = useState("");
  const [pendingMessage, setPendingMessage] = useState("");
  const [retryRequest, setRetryRequest] =
    useState<PendingRequest | null>(null);

  const active = useRef<AbortController | null>(null);

  useEffect(() => {
    return () => {
      active.current?.abort();
      active.current = null;
    };
  }, []);

  const execute = useCallback(
    async (operation: PendingRequest) => {
      if (active.current) return;

      const controller = new AbortController();

      active.current = controller;

      setSending(true);
      setStreamedContent("");
      setError("");
      setPendingMessage(operation.request.message);
      setRetryRequest(operation);

      try {
        const turn = streamingEnabled
          ? await sendAiStreamingMessage(
              operation.conversationId,
              operation.request,
              (delta) => {
                if (
                  !controller.signal.aborted &&
                  active.current === controller
                ) {
                  setStreamedContent(
                    (previous) => previous + delta,
                  );
                }
              },
              controller.signal,
            )
          : await aiConversationService.send(
              operation.conversationId,
              operation.request,
              controller.signal,
            );

        if (
          controller.signal.aborted ||
          active.current !== controller
        ) {
          return;
        }

        onCompleted(turn);
        setRetryRequest(null);
      } catch (cause) {
        if (
          !controller.signal.aborted &&
          active.current === controller
        ) {
          const code =
            cause instanceof AiStreamingError
              ? cause.code
              : "unknown";

          setError(getAiStreamingErrorMessage(code));

          if (
            code === "output_limit" ||
          code === "daily_quota_exceeded" ||
            code === "access_revoked" ||
            code === "InvalidRequest"
          ) {
            setRetryRequest(null);
          }
        }
      } finally {
        if (active.current === controller) {
          active.current = null;
          setSending(false);
          setPendingMessage("");
        setStreamedContent("");
        }
      }
    },
    [onCompleted, streamingEnabled],
  );

  const send = useCallback(
    (conversationId: string, message: string, includeBusinessContext = false) => {
      const normalized = message.trim();

      if (!normalized || normalized.length > 1000) {
        return;
      }

      void execute({
        conversationId,
        request: {
          message: normalized,
          requestId: crypto.randomUUID(),
          ...(includeBusinessContext
            ? { includeBusinessContext: true }
            : {}),
        },
      });
    },
    [execute],
  );

  const regenerate = useCallback(
    (
      conversationId: string,
      messages: readonly AiConversationMessage[],
      includeBusinessContext = false,
    ) => {
      const request = prepareAiRegeneration(
        messages,
        includeBusinessContext,
      );

      if (!request || active.current) return;

      void execute({
        conversationId,
        request,
      });
    },
    [execute],
  );

  const retry = useCallback(() => {
    if (retryRequest) {
      void execute(retryRequest);
    }
  }, [retryRequest, execute]);

  const stop = useCallback(() => {
    active.current?.abort();
    active.current = null;

    setSending(false);
    setPendingMessage("");
        setStreamedContent("");
    setError("");
  }, []);

  const clear = useCallback(() => {
    stop();
    setRetryRequest(null);
  }, [stop]);

  return {
    sending,
    error,
    pendingMessage,
    streamedContent,
    retryRequest,
    send,
    regenerate,
    retry,
    stop,
    clear,
  };
}
