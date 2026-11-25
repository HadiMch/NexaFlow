import api from "./api";

import type {
  AccountProfile,
  UpdateAccountProfileRequest,
} from "../types/account";

const PROFILE_ENDPOINT = "/account/profile";

export const accountService = {
  async getProfile(signal?: AbortSignal): Promise<AccountProfile> {
    const response = await api.get<AccountProfile>(PROFILE_ENDPOINT, {
      signal,
    });

    return response.data;
  },

  async updateProfile(
    request: UpdateAccountProfileRequest,
  ): Promise<AccountProfile> {
    const response = await api.put<AccountProfile>(PROFILE_ENDPOINT, {
      firstName: request.firstName.trim(),
      lastName: request.lastName.trim(),
    });

    return response.data;
  },
};
