import { isRecipientEndpoint } from "./recipientEndpoints";
import {
  ACCOUNT_SESSION_HEADER,
  captureAccountSessionRevision,
  getSelectedAccountSession,
} from "./accountSessionSelection";
import axios from "axios";
import type { AxiosInstance } from "axios";

import { clearCsrfToken, getCsrfToken } from "./csrfService";
import { notifyWorkspaceAccessDenied } from "./workspaceAccessEvents";

import {
  captureSessionGeneration,
  isAuthenticationEndpoint,
  isCurrentSessionGeneration,
  notifySessionExpired,
} from "./sessionEvents";

import {
  assertWorkspaceCurrent,
  captureWorkspace,
  hasWorkspaceChanged,
  registerWorkspaceRequest,
  StaleWorkspaceRequestError,
} from "./workspaceRequestGuard";

function isMfaLoginEndpoint(url?: string): boolean {
  return url?.split(/[?#]/, 1)[0] === "/auth/mfa/complete";
}

function isAccountEndpoint(url?: string): boolean {
  const path = url?.split(/[?#]/, 1)[0];
  return path === "/account" || path?.startsWith("/account/") === true;
}



function isPasswordRecoveryEndpoint(url?: string): boolean {
  const path = url?.split(/[?#]/, 1)[0];

  return (
    path === "/account/password-reset/request" ||
    path === "/account/password-reset/confirm"
  );
}

export function registerApiInterceptors(api: AxiosInstance): void {
  const requestGenerations = new WeakMap<object, number>();
  const requestSessionRevisions = new WeakMap<object, number>();

  api.interceptors.request.use(async (config) => {
    // Capture the generation before any asynchronous work.
    requestGenerations.set(config, captureSessionGeneration());

    const selectedSession = getSelectedAccountSession();
    const sessionRevision = captureAccountSessionRevision();

    requestSessionRevisions.set(config, sessionRevision);

    if (selectedSession) {
      config.headers.set(ACCOUNT_SESSION_HEADER, selectedSession);
    } else {
      config.headers.delete(ACCOUNT_SESSION_HEADER);
    }

    const method = (config.method ?? "get").toLowerCase();

    const isAuthEndpoint = isAuthenticationEndpoint(config.url) || isMfaLoginEndpoint(config.url);

    const workspaceSnapshot =
      isAuthEndpoint ||
      isAccountEndpoint(config.url) ||
      isRecipientEndpoint(config.url)
        ? null
        : captureWorkspace();

    if (workspaceSnapshot) {
      config.headers.set("X-Workspace-Id", workspaceSnapshot.workspaceId);
    } else {
      config.headers.delete("X-Workspace-Id");
    }

    const requiresCsrf = ["post", "put", "patch", "delete"].includes(method);

    if (requiresCsrf) {
      const token = await getCsrfToken(api);

      const requestGeneration = requestGenerations.get(config);

      if (
        requestGeneration === undefined ||
        !isCurrentSessionGeneration(requestGeneration) ||
        captureAccountSessionRevision() !== sessionRevision
      ) {
        throw new axios.CanceledError(
          "Authentication session changed while preparing the request.",
          config,
        );
      }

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
      const revision = requestSessionRevisions.get(response.config);

      if (
        revision !== undefined &&
        revision !== captureAccountSessionRevision()
      ) {
        return Promise.reject(
          new axios.CanceledError(
            "Response belongs to an outdated account session.",
            response.config,
          ),
        );
      }

      if (hasWorkspaceChanged(response.config)) {
        return Promise.reject(new StaleWorkspaceRequestError());
      }

      const requestGeneration = requestGenerations.get(response.config);

      if (
        requestGeneration !== undefined &&
        !isCurrentSessionGeneration(requestGeneration)
      ) {
        return Promise.reject(
          new axios.CanceledError(
            "Response belongs to an outdated authentication session.",
            response.config,
          ),
        );
      }

      return response;
    },

    (error: unknown) => {
      if (axios.isAxiosError(error)) {
        const config = error.config;

        const revision = config
          ? requestSessionRevisions.get(config)
          : undefined;

        if (
          revision !== undefined &&
          revision !== captureAccountSessionRevision()
        ) {
          return Promise.reject(error);
        }

        if (config && hasWorkspaceChanged(config)) {
          return Promise.reject(new StaleWorkspaceRequestError());
        }

        const requestGeneration = config
          ? requestGenerations.get(config)
          : undefined;

        // An old response must not invalidate a newer session.
        // Still reject the request to its original caller.
        if (
          requestGeneration !== undefined &&
          !isCurrentSessionGeneration(requestGeneration)
        ) {
          return Promise.reject(error);
        }

        const status = error.response?.status;

        if (status === 401) {
          clearCsrfToken();

          if (
            !isAuthenticationEndpoint(config?.url) &&
            !isMfaLoginEndpoint(config?.url) &&
            !isPasswordRecoveryEndpoint(config?.url)
          ) {
            notifySessionExpired();
          }
        }

        if (
          status === 403 &&
          config &&
          !isAuthenticationEndpoint(config.url) &&
          !isMfaLoginEndpoint(config.url) &&
          !isAccountEndpoint(config.url) &&
          !isRecipientEndpoint(config.url)
        ) {
          // A forbidden workspace request may indicate
          // changed membership or insufficient permissions.
          // Never interpret 403 as logout or retry the request.
          notifyWorkspaceAccessDenied();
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

      // Never automatically retry mutations.
      return Promise.reject(error);
    },
  );
}
