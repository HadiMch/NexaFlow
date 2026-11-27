import api from "./api";

import type {
  RequestPasswordResetRequest,
  RequestPasswordResetResponse,
  ConfirmPasswordResetRequest,
  ConfirmPasswordResetResponse,
} from "../types/passwordRecovery";

const REQUEST_ENDPOINT = "/account/password-reset/request";
const CONFIRM_ENDPOINT = "/account/password-reset/confirm";

export const passwordRecoveryService = {
  async requestPasswordReset(
    request: RequestPasswordResetRequest,
    signal?: AbortSignal,
  ): Promise<RequestPasswordResetResponse> {
    const response = await api.post<RequestPasswordResetResponse>(
      REQUEST_ENDPOINT,
      {
        email: request.email.trim(),
      },
      { signal },
    );

    return response.data;
  },

  async confirmPasswordReset(
    request: ConfirmPasswordResetRequest,
    signal?: AbortSignal,
  ): Promise<ConfirmPasswordResetResponse> {
    const response = await api.post<ConfirmPasswordResetResponse>(
      CONFIRM_ENDPOINT,
      {
        requestId: request.requestId,
        token: request.token,
        newPassword: request.newPassword,
        confirmNewPassword: request.confirmNewPassword,
      },
      { signal },
    );

    return response.data;
  },
};
