import axios from "axios";
import type { AxiosInstance } from "axios";

import { clearCsrfToken, getCsrfToken } from "./csrfService";

import {
  isAuthenticationEndpoint,
  notifySessionExpired,
} from "./sessionEvents";

import {
  assertWorkspaceCurrent,
  captureWorkspace,
  hasWorkspaceChanged,
  registerWorkspaceRequest,
  StaleWorkspaceRequestError,
} from "./workspaceRequestGuard";

export function registerApiInterceptors(api: AxiosInstance): void {
  api.interceptors.request.use(async (config) => {
    const method = (config.method ?? "get").toLowerCase();

    const isAuthEndpoint = isAuthenticationEndpoint(config.url);

    const workspaceSnapshot = isAuthEndpoint ? null : captureWorkspace();

    if (workspaceSnapshot) {
      config.headers.set("X-Workspace-Id", workspaceSnapshot.workspaceId);
    } else {
      config.headers.delete("X-Workspace-Id");
    }

    const requiresCsrf = ["post", "put", "patch", "delete"].includes(method);

    if (requiresCsrf) {
      const token = await getCsrfToken(api);

      config.headers.set("X-CSRF-TOKEN", token);
    }

    if (workspaceSnapshot) {
      assertWorkspaceCurrent(workspaceSnapshot);

      registerWorkspaceRequest(config, workspaceSnapshot);
    }

    return config;
  });

  api.interceptors.response.use(
    (response) => {
      if (hasWorkspaceChanged(response.config)) {
        return Promise.reject(new StaleWorkspaceRequestError());
      }

      return response;
    },

    (error: unknown) => {
      if (axios.isAxiosError(error)) {
        if (error.config && hasWorkspaceChanged(error.config)) {
          return Promise.reject(new StaleWorkspaceRequestError());
        }

        const status = error.response?.status;

        if (status === 401) {
          clearCsrfToken();

          if (!isAuthenticationEndpoint(error.config?.url)) {
            notifySessionExpired();
          }
        }

        if (status === 400) {
          const data: unknown = error.response?.data;

          if (
            typeof data === "object" &&
            data !== null &&
            "message" in data &&
            data.message === "Invalid or missing CSRF token."
          ) {
            clearCsrfToken();
          }
        }
      }

      // Do not automatically retry mutations.
      return Promise.reject(error);
    },
  );
}
