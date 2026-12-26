import api from "./api";
import { validateMfaEnrollment } from "../utils/mfaValidation";

import type {
  MfaStatus,
  MfaEnrollment,
  MfaRecoveryCodes,
  MfaManagementRequest,
} from "./mfaTypes";

export const accountMfaService = {
  async getStatus(): Promise<MfaStatus> {
    const response = await api.get<MfaStatus>(
      "/account/mfa/status",
    );

    return response.data;
  },

  async enroll(password: string): Promise<MfaEnrollment> {
    const response = await api.post<MfaEnrollment>(
      "/account/mfa/enroll",
      { password },
    );

    return validateMfaEnrollment(response.data);
  },

  async confirm(code: string): Promise<MfaRecoveryCodes> {
    const response = await api.post<MfaRecoveryCodes>(
      "/account/mfa/confirm",
      { code },
    );

    return response.data;
  },

  async disable(
    request: MfaManagementRequest,
  ): Promise<void> {
    await api.post<void>(
      "/account/mfa/disable",
      request,
    );
  },

  async regenerateRecoveryCodes(
    request: MfaManagementRequest,
  ): Promise<MfaRecoveryCodes> {
    const response = await api.post<MfaRecoveryCodes>(
      "/account/mfa/recovery-codes/regenerate",
      request,
    );

    return response.data;
  },
};
