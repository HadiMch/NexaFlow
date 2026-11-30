import api from "./api";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
  notifySessionExpired,
} from "./apiSecurity/sessionEvents";

import { broadcastSessionEnd } from "./sessionBroadcast";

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

    if (!isCurrentSessionGeneration(generation)) {
      return;
    }

    if (session.isCurrent) {
      notifySessionExpired();
    } else {
      broadcastSessionEnd();
    }
  },

  async revokeOthers(): Promise<void> {
    const generation = captureSessionGeneration();

    await api.post<void>(`${ENDPOINT}/revoke-others`);

    if (isCurrentSessionGeneration(generation)) {
      broadcastSessionEnd();
    }
  },
};
