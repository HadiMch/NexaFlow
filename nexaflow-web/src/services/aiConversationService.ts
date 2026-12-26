import api from './api'

import type {
  AiConversationCapabilities,
  AiConversationDetail,
  AiConversationListRequest,
  AiConversationPage,
  AiConversationSendRequest,
  AiConversationSummary,
  AiConversationTurn,
} from "../types/aiConversations";

const base = "/ai-assistant/conversations";

export const aiConversationService = {
  async capabilities(
    signal?: AbortSignal,
  ): Promise<AiConversationCapabilities> {
    const response = await api.get<AiConversationCapabilities>(
      `${base}/capabilities`,
      { signal },
    );

    return response.data;
  },

  async list(
    request: AiConversationListRequest = {},
    signal?: AbortSignal,
  ): Promise<AiConversationPage> {
    const response = await api.get<AiConversationPage>(base, {
      params: request,
      signal,
    });

    return response.data;
  },

  async get(
    id: string,
    signal?: AbortSignal,
  ): Promise<AiConversationDetail> {
    const response = await api.get<AiConversationDetail>(
      `${base}/${encodeURIComponent(id)}`,
      { signal },
    );

    return response.data;
  },

  async create(
    signal?: AbortSignal,
  ): Promise<AiConversationSummary> {
    const response = await api.post<AiConversationSummary>(
      base,
      undefined,
      { signal },
    );

    return response.data;
  },

  async rename(
    id: string,
    title: string,
    signal?: AbortSignal,
  ): Promise<void> {
    await api.put(
      `${base}/${encodeURIComponent(id)}/title`,
      { title },
      { signal },
    );
  },

  async remove(
    id: string,
    signal?: AbortSignal,
  ): Promise<void> {
    await api.delete(
      `${base}/${encodeURIComponent(id)}`,
      { signal },
    );
  },

  async send(
    id: string,
    request: AiConversationSendRequest,
    signal?: AbortSignal,
  ): Promise<AiConversationTurn> {
    const response = await api.post<AiConversationTurn>(
      `${base}/${encodeURIComponent(id)}/messages`,
      request,
      { signal },
    );

    return response.data;
  },
};