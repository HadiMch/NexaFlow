import type { ChatMessage } from "../../types/aiAssistant";

import type {
  AiConversationMessage,
} from "../../types/aiConversations";

export function mapPersistentMessages(
  messages: AiConversationMessage[],
): ChatMessage[] {
  return [...messages]
    .sort((left, right) => left.sequence - right.sequence)
    .map((message) => ({
      id: message.id,
      role: message.role,
      content: message.content,
      timestamp: message.createdAt,
    }));
}

export function mergePersistentMessages(
  current: AiConversationMessage[],
  incoming: AiConversationMessage[],
): AiConversationMessage[] {
  const messages = new Map<string, AiConversationMessage>();

  for (const message of [...current, ...incoming]) {
    messages.set(message.id, message);
  }

  return Array.from(messages.values())
    .sort((left, right) => left.sequence - right.sequence);
}
