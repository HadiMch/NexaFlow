import type { AiConversationTurn } from "./aiConversations";

interface AiStreamDelta {
  type: "delta";
  content: string;
}

interface AiStreamCompleted {
  type: "completed";
  turn: AiConversationTurn;
}

interface AiStreamError {
  type: "error";
  code: string;
  message: string;
}

export type AiStreamEvent =
  | AiStreamDelta
  | AiStreamCompleted
  | AiStreamError;

export class AiStreamingError extends Error {
  readonly code: string;

  constructor(code: string, message: string) {
    super(message);
    this.name = "AiStreamingError";
    this.code = code;
  }
}
