import api from "./api";
import type { AiBusinessInsights } from "../types/aiBusinessInsights";

export async function getAiBusinessInsights(
  signal?: AbortSignal,
): Promise<AiBusinessInsights> {
  const response = await api.get<AiBusinessInsights>(
    "/ai-assistant/conversations/business-insights",
    { signal },
  );

  return response.data;
}
