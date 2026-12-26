import { securityActivityDateRange } from "../utils/securityActivityDate";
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
    date?: string,
  ): Promise<AccountSecurityEventPage> {
    const response = await api.get<AccountSecurityEventPage>(
      ENDPOINT,
      {
        params: {
          page,
          pageSize,
          ...(date ? securityActivityDateRange(date) : {}),
        },
        signal,
      },
    );

    return response.data;
  },
};
