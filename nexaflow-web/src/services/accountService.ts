import api from "./api";

import {
  captureSessionGeneration,
  isCurrentSessionGeneration,
  notifySessionExpired,
} from "./apiSecurity/sessionEvents";

import type {
  AccountProfile,
  UpdateAccountProfileRequest,
  ChangePasswordRequest,
} from "../types/account";

const PROFILE_ENDPOINT = "/account/profile";
const PASSWORD_ENDPOINT = "/account/change-password";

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
      ...(request.firstName !== undefined ? { firstName: request.firstName.trim() } : {}),
      ...(request.lastName !== undefined ? { lastName: request.lastName.trim() } : {}),
      ...(request.displayName !== undefined
        ? { displayName: request.displayName.trim() }
        : {}),
    });

    return response.data;
  },

  async changePassword(request: ChangePasswordRequest): Promise<void> {
    const generation = captureSessionGeneration();

    await api.post<void>(PASSWORD_ENDPOINT, {
      currentPassword: request.currentPassword,
      newPassword: request.newPassword,
      confirmNewPassword: request.confirmNewPassword,
    });

    if (isCurrentSessionGeneration(generation)) {
      notifySessionExpired();
    }
  },
};
