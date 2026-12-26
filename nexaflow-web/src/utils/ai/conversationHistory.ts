import type {
  AiConversationSummary,
} from "../../types/aiConversations";

export function mergeAiConversations(
  current: AiConversationSummary[],
  incoming: AiConversationSummary[],
): AiConversationSummary[] {
  const conversations = new Map<string, AiConversationSummary>();

  for (const item of current) {
    conversations.set(item.id, item);
  }

  for (const item of incoming) {
    const existing = conversations.get(item.id);

    if (
      !existing ||
      Date.parse(item.updatedAt) >= Date.parse(existing.updatedAt)
    ) {
      conversations.set(item.id, item);
    }
  }

  return Array.from(conversations.values()).sort((left, right) => {
    const difference =
      Date.parse(right.updatedAt) - Date.parse(left.updatedAt);

    if (difference !== 0) {
      return difference;
    }

    return right.id.localeCompare(left.id);
  });
}
