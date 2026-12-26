export interface AiConversationSummary {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
  messageCount: number;
}

export interface AiConversationMessage {
  id: string;
  sequence: number;
  role: "user" | "assistant";
  content: string;
  model: string | null;
  createdAt: string;
}

export interface AiConversationDetail {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
  messages: AiConversationMessage[];
}

export interface AiConversationPage {
  items: AiConversationSummary[];
  hasMore: boolean;
  nextUpdatedAt: string | null;
  nextId: string | null;
}

export interface AiConversationListRequest {
  search?: string;
  limit?: number;
  beforeUpdatedAt?: string;
  beforeId?: string;
}

export interface AiConversationTurn {
  conversationId: string;
  userMessage: AiConversationMessage;
  assistantMessage: AiConversationMessage;
  title: string;
  updatedAt: string;
}

export interface AiConversationCapabilities {
  persistentConversations: boolean;
  streaming: boolean;
  businessContext?: boolean;
}

export interface AiConversationSendRequest {
  message: string;
  requestId: string;
  includeBusinessContext?: boolean;
}
