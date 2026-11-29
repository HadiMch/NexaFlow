import api from "./api";

import type {
  AccountSecurityEventPage,
} from "../types/accountSecurityActivity";

const ENDPOINT = "/account/security-activity";

export const accountSecurityActivityService = {
  async list(
    page = 1,
    pageSize = 20,
    signal?: AbortSignal,
  ): Promise<AccountSecurityEventPage> {
    const response = await api.get<AccountSecurityEventPage>(
      ENDPOINT,
      {
        params: { page, pageSize },
        signal,
      },
    );

    return response.data;
  },
};
