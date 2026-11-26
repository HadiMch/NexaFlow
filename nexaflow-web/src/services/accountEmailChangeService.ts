import api from "./api";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
  notifySessionExpired,
} from "./apiSecurity/sessionEvents";

import type {
  RequestEmailChangeRequest,
  RequestEmailChangeResponse,
  ConfirmEmailChangeRequest,
  ConfirmEmailChangeResponse,
} from "../types/account";

const REQUEST_ENDPOINT = "/account/email-change/request";
const CONFIRM_ENDPOINT = "/account/email-change/confirm";

export const accountEmailChangeService = {
  async requestEmailChange(
    request: RequestEmailChangeRequest,
    signal?: AbortSignal,
  ): Promise<RequestEmailChangeResponse> {
    const response = await api.post<RequestEmailChangeResponse>(
      REQUEST_ENDPOINT,
      {
        newEmail: request.newEmail.trim(),
        currentPassword: request.currentPassword,
      },
      { signal },
    );

    return response.data;
  },

  async confirmEmailChange(
    request: ConfirmEmailChangeRequest,
    onConfirmed?: () => void,
  ): Promise<ConfirmEmailChangeResponse> {
    const generation = captureSessionGeneration();

    const response = await api.post<ConfirmEmailChangeResponse>(
      CONFIRM_ENDPOINT,
      {
        requestId: request.requestId,
        token: request.token,
      },
    );

    if (
      response.data.requiresReauthentication &&
      isCurrentSessionGeneration(generation)
    ) {
      try {
        onConfirmed?.();
      } finally {
        if (isCurrentSessionGeneration(generation)) {
          notifySessionExpired();
        }
      }
    }

    return response.data;
  },
};
