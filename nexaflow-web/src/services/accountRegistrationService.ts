import api from "./api";

import type {
  RegisterAccountRequest,
  ConfirmRegistrationRequest,
  ResendRegistrationRequest,
  RegistrationAcceptedResponse,
  ConfirmRegistrationResponse,
} from "../types/accountRegistration";

const REGISTER_ENDPOINT = "/auth/register";
const CONFIRM_ENDPOINT = "/auth/register/confirm";
const RESEND_ENDPOINT = "/auth/register/resend";

export const accountRegistrationService = {
  async register(
    request: RegisterAccountRequest,
    signal?: AbortSignal,
  ): Promise<RegistrationAcceptedResponse> {
    const response = await api.post<RegistrationAcceptedResponse>(
      REGISTER_ENDPOINT,
      {
        email: request.email.trim(),
        password: request.password,
        confirmPassword: request.confirmPassword,
        workspaceName: request.workspaceName.trim(),
      },
      { signal },
    );

    return response.data;
  },

  async confirm(
    request: ConfirmRegistrationRequest,
    signal?: AbortSignal,
  ): Promise<ConfirmRegistrationResponse> {
    const response = await api.post<ConfirmRegistrationResponse>(
      CONFIRM_ENDPOINT,
      {
        requestId: request.requestId,
        token: request.token,
        password: request.password,
      },
      { signal },
    );

    return response.data;
  },

  async resend(
    request: ResendRegistrationRequest,
    signal?: AbortSignal,
  ): Promise<RegistrationAcceptedResponse> {
    const response = await api.post<RegistrationAcceptedResponse>(
      RESEND_ENDPOINT,
      {
        email: request.email.trim(),
      },
      { signal },
    );

    return response.data;
  },
};
