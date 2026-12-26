import {
  AiStreamingError,
  type AiStreamEvent,
} from "../../types/aiStreaming";

const maximumEventLength = 1048576;

function isRecord(
  value: unknown,
): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

function isValidMessage(
  value: unknown,
  role: "user" | "assistant",
): boolean {
  return (
    isRecord(value) &&
    typeof value.id === "string" &&
    value.id.length > 0 &&
    value.role === role &&
    typeof value.sequence === "number" &&
    Number.isSafeInteger(value.sequence) &&
    value.sequence > 0 &&
    typeof value.content === "string" &&
    value.content.trim().length > 0 &&
    value.content.length <= (role === "user" ? 1000 : 65536) &&
    typeof value.createdAt === "string" &&
    Number.isFinite(Date.parse(value.createdAt)) &&
    (
      value.model === null ||
      (
        typeof value.model === "string" &&
        value.model.length <= 160
      )
    )
  );
}

function isValidTurn(value: unknown): boolean {
  if (
    !isRecord(value) ||
    typeof value.conversationId !== "string" ||
    typeof value.title !== "string" ||
    value.title.length > 160 ||
    typeof value.updatedAt !== "string" ||
    !Number.isFinite(Date.parse(value.updatedAt)) ||
    !isValidMessage(value.userMessage, "user") ||
    !isValidMessage(value.assistantMessage, "assistant")
  ) {
    return false;
  }

  const user = value.userMessage as Record<string, unknown>;
  const assistant =
    value.assistantMessage as Record<string, unknown>;

  return (
    user.id !== assistant.id &&
    Number(assistant.sequence) === Number(user.sequence) + 1
  );
}

function parseEvent(line: string): AiStreamEvent {
  const event = JSON.parse(line);

  if (!event || typeof event !== "object") {
    throw new AiStreamingError(
      "invalid_event",
      "The AI response contained an invalid event.",
    );
  }

  if (
    event.type === "delta" &&
    typeof event.content === "string"
  ) {
    return event;
  }

  if (
    event.type === "completed" &&
    isValidTurn(event.turn)
  ) {
    return event;
  }

  if (
    event.type === "error" &&
    typeof event.code === "string" &&
    typeof event.message === "string"
  ) {
    return event;
  }

  throw new AiStreamingError(
    "invalid_event",
    "The AI response contained an unsupported event.",
  );
}

export async function* readAiNdjsonStream(
  stream: ReadableStream<Uint8Array>,
  signal?: AbortSignal,
): AsyncGenerator<AiStreamEvent> {
  const reader = stream.getReader();
  const decoder = new TextDecoder("utf-8", { fatal: true });

  let buffer = "";
  let terminal = false;

  const abort = () => {
    void reader.cancel().catch(() => undefined);
  };

  signal?.addEventListener("abort", abort, { once: true });

  try {
    while (true) {
      signal?.throwIfAborted();

      const { value, done } = await reader.read();

      signal?.throwIfAborted();

      if (done) {
        buffer += decoder.decode();
        break;
      }

      buffer += decoder.decode(value, { stream: true });

      let newline = buffer.indexOf("\n");

      while (newline !== -1) {
        const line = buffer.slice(0, newline).trim();
        buffer = buffer.slice(newline + 1);

        if (line.length > maximumEventLength) {
          throw new AiStreamingError(
            "event_limit",
            "The AI response exceeded its event limit.",
          );
        }

        if (line) {
          if (terminal) {
            throw new AiStreamingError(
              "invalid_sequence",
              "Unexpected event after response completion.",
            );
          }

          const event = parseEvent(line);

          terminal =
            event.type === "completed" ||
            event.type === "error";

          yield event;
        }

        newline = buffer.indexOf("\n");
      }

      if (buffer.length > maximumEventLength) {
        throw new AiStreamingError(
          "event_limit",
          "The AI response exceeded its event limit.",
        );
      }
    }

    if (buffer.trim() || !terminal) {
      throw new AiStreamingError(
        "incomplete_response",
        "The AI response was interrupted.",
      );
    }
  } finally {
    signal?.removeEventListener("abort", abort);

    try {
      await reader.cancel();
    } catch {
      // The transport may already be closed.
    }

    reader.releaseLock();
  }
}
