import api from "./api";
import type { RememberedAccountSession } from "./authService";
import { validateRememberedSessions } from "./rememberedSessionValidation";

export const rememberedSessionService = {
  async list(): Promise<RememberedAccountSession[]> {
    const response = await api.post<unknown>(
      "/auth/remembered-sessions/list",
    );

    return validateRememberedSessions(response.data);
  },
};
