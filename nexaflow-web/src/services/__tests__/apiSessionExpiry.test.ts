import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { AxiosError } from "axios";
import type { AxiosAdapter, InternalAxiosRequestConfig } from "axios";

import api, { onSessionExpired } from "../api";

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
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it("notifies subscribers when a business request returns 401", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    const adapter: AxiosAdapter = async (config) => {
      if (config.url === "/customers") {
        throw unauthorized(config);
      }

      return harness.adapter(config);
    };

    api.defaults.adapter = adapter;

    try {
      await expect(api.get("/customers")).rejects.toBeInstanceOf(AxiosError);

      expect(listener).toHaveBeenCalledOnce();
    } finally {
      unsubscribe();
    }
  });

  it("does not notify subscribers after failed login", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    api.defaults.adapter = async (config) => {
      if (config.url === "/auth/login") {
        throw unauthorized(config);
      }

      return harness.adapter(config);
    };

    try {
      await expect(
        api.post("/auth/login", {
          email: "test@example.com",
          password: "IncorrectPassword!",
        }),
      ).rejects.toBeInstanceOf(AxiosError);

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });

  it("stops notifying unsubscribed listeners", async () => {
    const listener = vi.fn();

    const unsubscribe = onSessionExpired(listener);
    unsubscribe();

    api.defaults.adapter = async (config) => {
      if (config.url === "/customers") {
        throw unauthorized(config);
      }

      return harness.adapter(config);
    };

    await expect(api.get("/customers")).rejects.toBeInstanceOf(AxiosError);

    expect(listener).not.toHaveBeenCalled();
  });
});
