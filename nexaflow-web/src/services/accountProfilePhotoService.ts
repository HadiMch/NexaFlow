import api from "./api";
import type { AccountProfile } from "../types/account";

const ENDPOINT = "/account/profile/photo";

export const accountProfilePhotoService = {
  async get(signal?: AbortSignal): Promise<Blob> {
    const response = await api.get<Blob>(ENDPOINT, {
      responseType: "blob",
      signal,
    });

    return response.data;
  },

  async upload(
    file: File,
    signal?: AbortSignal,
  ): Promise<AccountProfile> {
    const body = new FormData();
    body.append("photo", file, file.name);

    const response = await api.post<AccountProfile>(
      ENDPOINT,
      body,
      {
        headers: {
          "Content-Type": undefined,
        },
        signal,
        timeout: 60000,
      },
    );

    return response.data;
  },

  async remove(signal?: AbortSignal): Promise<AccountProfile> {
    const response = await api.delete<AccountProfile>(ENDPOINT, {
      signal,
    });

    return response.data;
  },
};
