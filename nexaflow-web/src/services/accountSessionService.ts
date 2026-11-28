import api from "./api";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
  notifySessionExpired,
} from "./apiSecurity/sessionEvents";

import type { AccountSession } from "../types/accountSession";

const ENDPOINT = "/account/sessions";

export const accountSessionService = {
  async list(signal?: AbortSignal): Promise<AccountSession[]> {
    const response = await api.get<AccountSession[]>(ENDPOINT, {
      signal,
    });

    return response.data;
  },

  async revoke(session: AccountSession): Promise<void> {
    const generation = captureSessionGeneration();

    await api.delete<void>(
      `${ENDPOINT}/${encodeURIComponent(session.id)}`,
    );

    if (
      session.isCurrent &&
      isCurrentSessionGeneration(generation)
    ) {
      notifySessionExpired();
    }
  },

  async revokeOthers(): Promise<void> {
    await api.post<void>(`${ENDPOINT}/revoke-others`);
  },
};
