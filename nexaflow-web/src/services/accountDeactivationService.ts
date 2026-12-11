import api from "./api";
import { notifySessionExpired } from "./apiSecurity/sessionEvents";
import type { PasskeyDeactivationProof } from "./accountPasskeyService";

export interface DeactivateAccountRequest {
  password: string;
  code?: string;
  useRecoveryCode: boolean;
  passkeyCeremonyId?: string;
  passkeyAssertion?: PasskeyDeactivationProof["assertionResponse"];
  confirmDeactivation: true;
}

export const accountDeactivationService = {
  async deactivate(request: DeactivateAccountRequest): Promise<void> {
    await api.post<void>("/account/deactivation", request);

    notifySessionExpired();
  },
};