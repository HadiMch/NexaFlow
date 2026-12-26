import type {
  AiConversationMessage,
  AiConversationSendRequest,
} from "../../types/aiConversations";

export function prepareAiRegeneration(
  messages: readonly AiConversationMessage[],
  includeBusinessContext = false,
): AiConversationSendRequest | null {
  const assistant = messages.at(-1);
  const user = messages.at(-2);

  if (
    !assistant ||
    !user ||
    assistant.role !== "assistant" ||
    user.role !== "user" ||
    assistant.sequence !== user.sequence + 1
  ) {
    return null;
  }

  const message = user.content.trim();

  if (!message || message.length > 1000) {
    return null;
  }

  return {
    message,
    requestId: crypto.randomUUID(),
    ...(includeBusinessContext
      ? { includeBusinessContext: true }
      : {}),
  };
}
