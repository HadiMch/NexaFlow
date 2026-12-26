import api from "./api";

import type {
  AiConversationSendRequest,
  AiConversationTurn,
} from "../types/aiConversations";

import { AiStreamingError } from "../types/aiStreaming";

import {
  readAiNdjsonStream,
} from "../utils/ai/readAiNdjsonStream";

import {
  captureAiStreamingContext,
} from "./aiStreamingContext";

const maximumStreamDuration = 330000;

export async function sendAiStreamingMessage(
  conversationId: string,
  request: AiConversationSendRequest,
  onDelta: (content: string) => void,
  signal?: AbortSignal,
): Promise<AiConversationTurn> {
  const context = captureAiStreamingContext();
  const controller = new AbortController();

  const abort = () => controller.abort(signal?.reason);

  signal?.addEventListener("abort", abort, { once: true });

  if (signal?.aborted) {
    abort();
  }

  const timeout = window.setTimeout(() => {
    controller.abort(
      new DOMException(
        "The AI response timed out.",
        "TimeoutError",
      ),
    );
  }, maximumStreamDuration);

  const assertCurrent = () => {
    controller.signal.throwIfAborted();
    context.assertCurrent();
  };

  const contextMonitor = window.setInterval(() => {
    try {
      context.assertCurrent();
    } catch (error) {
      controller.abort(error);
    }
  }, 500);

  let stream: ReadableStream<Uint8Array> | undefined;

  try {
    assertCurrent();

    const response =
      await api.post<ReadableStream<Uint8Array>>(
        `/ai-assistant/conversations/${encodeURIComponent(conversationId)}/messages/stream`,
        request,
        {
          adapter: "fetch",
          responseType: "stream",
          signal: controller.signal,
          timeout: 0,
          headers: {
            Accept: "application/x-ndjson",
          },
        },
      );

    stream = response.data;

    assertCurrent();

    const contentType = String(
      response.headers["content-type"] ?? "",
    );

    if (!contentType.includes("application/x-ndjson")) {
      throw new AiStreamingError(
        "invalid_content_type",
        "The AI service returned an unexpected response.",
      );
    }

    let completed: AiConversationTurn | null = null;
    let totalCharacters = 0;

    for await (const event of
      readAiNdjsonStream(stream, controller.signal)) {
      assertCurrent();

      if (event.type === "delta") {
        totalCharacters += event.content.length;

        if (totalCharacters > 65536) {
          throw new AiStreamingError(
            "response_limit",
            "The AI response exceeded its permitted length.",
          );
        }

        onDelta(event.content);
      } else if (event.type === "error") {
        throw new AiStreamingError(
          event.code,
          event.message,
        );
      } else {
        if (event.turn.conversationId !== conversationId) {
          throw new AiStreamingError(
            "conversation_mismatch",
            "The AI response could not be verified.",
          );
        }

        completed = event.turn;
      }
    }

    assertCurrent();

    if (!completed) {
      throw new AiStreamingError(
        "incomplete_response",
        "The AI response was interrupted.",
      );
    }

    return completed;
  } finally {
    window.clearTimeout(timeout);
    window.clearInterval(contextMonitor);
    signal?.removeEventListener("abort", abort);

    controller.abort();

    if (stream && !stream.locked) {
      await stream.cancel().catch(() => undefined);
    }
  }
}
