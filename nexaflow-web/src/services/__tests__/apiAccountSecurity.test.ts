import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError } from "axios";
import type { AxiosResponse, InternalAxiosRequestConfig } from "axios";

import api from "../api";
import { accountService } from "../accountService";
import { clearWorkspace } from "../workspaceSelection";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import { onWorkspaceAccessDenied } from "../apiSecurity/workspaceAccessEvents";

import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";

const ENDPOINT = "/account/profile";

describe("Account API security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it("retrieves the profile without an active workspace", async () => {
    clearWorkspace();

    await expect(accountService.getProfile()).resolves.toBeDefined();

    expect(harness.requests).toContainEqual({
      method: "get",
      url: ENDPOINT,
      csrf: undefined,
    });
  });

  it("does not attach a workspace header to account requests", async () => {
    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        expect(config.headers.get("X-Workspace-Id")).toBeUndefined();
      }

      return harness.adapter(config);
    };

    await accountService.getProfile();

    await accountService.updateProfile({
      firstName: "Test",
      lastName: "User",
    });

    expect(
      harness.requests.filter((request) => request.url === ENDPOINT),
    ).toHaveLength(2);
  });

  it("protects profile updates with CSRF without a workspace", async () => {
    clearWorkspace();

    await accountService.updateProfile({
      firstName: "Test",
      lastName: "User",
    });

    expect(harness.csrfRequests).toBe(1);

    expect(harness.requests).toContainEqual({
      method: "put",
      url: ENDPOINT,
      csrf: "csrf-token-1",
    });
  });

  it("does not trigger workspace access notifications on account 403", async () => {
    const workspaceListener = vi.fn();
    const sessionListener = vi.fn();

    const unsubscribeWorkspace = onWorkspaceAccessDenied(workspaceListener);

    const unsubscribeSession = onSessionExpired(sessionListener);

    let attempts = 0;

    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        attempts += 1;
        throw createHttpError(config, 403);
      }

      return harness.adapter(config);
    };

    try {
      await expect(
        accountService.updateProfile({
          firstName: "Test",
          lastName: "User",
        }),
      ).rejects.toMatchObject({
        response: { status: 403 },
      });

      expect(attempts).toBe(1);
      expect(workspaceListener).not.toHaveBeenCalled();
      expect(sessionListener).not.toHaveBeenCalled();
    } finally {
      unsubscribeWorkspace();
      unsubscribeSession();
    }
  });

  it("notifies session expiration on account 401", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        throw createHttpError(config, 401);
      }

      return harness.adapter(config);
    };

    try {
      await expect(accountService.getProfile()).rejects.toMatchObject({
        response: { status: 401 },
      });

      expect(listener).toHaveBeenCalledOnce();
    } finally {
      unsubscribe();
    }
  });

  it("accepts an account response after workspace selection changes", async () => {
    let release!: () => void;
    let markStarted!: () => void;

    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });

    const started = new Promise<void>((resolve) => {
      markStarted = resolve;
    });

    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        markStarted();
        await gate;
      }

      return harness.adapter(config);
    };

    const pending = accountService.getProfile();

    await started;

    clearWorkspace();

    release();

    await expect(pending).resolves.toBeDefined();
  });

  it("rejects profile responses from an outdated authentication session", async () => {
    let resolveResponse!: (response: AxiosResponse) => void;
    let requestConfig!: InternalAxiosRequestConfig;
    let markStarted!: () => void;

    const started = new Promise<void>((resolve) => {
      markStarted = resolve;
    });

    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        requestConfig = config;
        markStarted();

        return new Promise<AxiosResponse>((resolve) => {
          resolveResponse = resolve;
        });
      }

      return harness.adapter(config);
    };

    const pending = accountService.getProfile();

    const rejection = expect(pending).rejects.toMatchObject({
      code: "ERR_CANCELED",
    });

    await started;

    resetSessionExpiration();

    resolveResponse({
      data: {
        id: "old-user",
        email: "old@example.com",
      },
      status: 200,
      statusText: "OK",
      headers: {},
      config: requestConfig,
    });

    await rejection;
  });

  it("blocks profile updates after a session change during CSRF acquisition", async () => {
    let resolveCsrf!: (response: AxiosResponse) => void;
    let csrfConfig!: InternalAxiosRequestConfig;
    let markStarted!: () => void;

    const started = new Promise<void>((resolve) => {
      markStarted = resolve;
    });

    let mutationSent = false;

    api.defaults.adapter = async (config) => {
      if (config.url === "/auth/csrf") {
        csrfConfig = config;
        markStarted();

        return new Promise<AxiosResponse>((resolve) => {
          resolveCsrf = resolve;
        });
      }

      if (config.url === ENDPOINT) {
        mutationSent = true;
      }

      return harness.adapter(config);
    };

    const pending = accountService.updateProfile({
      firstName: "Test",
      lastName: "User",
    });

    const rejection = expect(pending).rejects.toMatchObject({
      code: "ERR_CANCELED",
    });

    await started;

    resetSessionExpiration();

    resolveCsrf({
      data: { token: "old-session-csrf-token" },
      status: 200,
      statusText: "OK",
      headers: {},
      config: csrfConfig,
    });

    await rejection;

    expect(mutationSent).toBe(false);
  });
});

function createHttpError(
  config: InternalAxiosRequestConfig,
  status: number,
): AxiosError {
  return new AxiosError(
    "Account request rejected",
    "ERR_BAD_RESPONSE",
    config,
    undefined,
    {
      data: {},
      status,
      statusText: "Rejected",
      headers: {},
      config,
    },
  );
}
