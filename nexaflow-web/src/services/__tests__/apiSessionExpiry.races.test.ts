import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError } from "axios";
import type { AxiosResponse, InternalAxiosRequestConfig } from "axios";
import api from "../api";
import { captureSessionGeneration, onSessionExpired, resetSessionExpiration } from "../apiSecurity/sessionEvents";
import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";
function unauthorized(config: InternalAxiosRequestConfig): AxiosError {
  return new AxiosError("Unauthorized", "ERR_BAD_RESPONSE", config, undefined, {
    data: {},
    status: 401,
    statusText: "Unauthorized",
    headers: {},
    config,
  });
}

describe("API session-expiration notifications", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it("ignores an old 401 after a newer session is established", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    let rejectOldRequest: ((error: AxiosError) => void) | undefined;

    let oldRequestConfig: InternalAxiosRequestConfig | undefined;

    let markStarted!: () => void;

    const started = new Promise<void>((resolve) => {
      markStarted = resolve;
    });

    api.defaults.adapter = async (config) => {
      if (config.url === "/customers") {
        oldRequestConfig = config;
        markStarted();

        return new Promise((_, reject) => {
          rejectOldRequest = reject;
        });
      }

      return harness.adapter(config);
    };

    try {
      const initialGeneration = captureSessionGeneration();

      // Begin a business request using the old session.
      const pendingRequest = api.get("/customers");
      const rejection =
        expect(pendingRequest).rejects.toBeInstanceOf(AxiosError);

      await started;

      // Simulate successful authentication establishing a new session.
      resetSessionExpiration();

      expect(captureSessionGeneration()).toBe(initialGeneration + 1);

      // The older request now receives its delayed 401.
      rejectOldRequest?.(unauthorized(oldRequestConfig!));

      await rejection;

      // The new session must not be invalidated.
      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });


  it("rejects a successful response from an outdated authentication session", async () => {
    let resolveOldRequest!: (response: AxiosResponse) => void;
    let oldRequestConfig!: InternalAxiosRequestConfig;
    let markStarted!: () => void;

    const started = new Promise<void>((resolve) => {
      markStarted = resolve;
    });

    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    api.defaults.adapter = async (config) => {
      if (config.url === "/customers") {
        oldRequestConfig = config;
        markStarted();

        return new Promise<AxiosResponse>((resolve) => {
          resolveOldRequest = resolve;
        });
      }

      return harness.adapter(config);
    };

    try {
      const initialGeneration = captureSessionGeneration();

      const pendingRequest = api.get("/customers");

      // Attach rejection handling before resolving the request.
      const rejection = expect(pendingRequest).rejects.toMatchObject({
        code: "ERR_CANCELED",
      });

      await started;

      resetSessionExpiration();

      expect(captureSessionGeneration()).toBe(initialGeneration + 1);

      resolveOldRequest({
        data: [{ id: 1, name: "Old Session Customer" }],
        status: 200,
        statusText: "OK",
        headers: {},
        config: oldRequestConfig,
      });

      await rejection;

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });


  it("does not send a mutation after the session changes during CSRF acquisition", async () => {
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

      if (config.url === "/customers") {
        mutationSent = true;
      }

      return harness.adapter(config);
    };

    const pendingMutation = api.post("/customers", {
      name: "Should Not Be Created",
    });

    const rejection = expect(pendingMutation).rejects.toMatchObject({
      code: "ERR_CANCELED",
    });

    await started;

    // The session changes while the CSRF request is pending.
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
