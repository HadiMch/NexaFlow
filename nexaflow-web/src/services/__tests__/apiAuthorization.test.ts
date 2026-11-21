import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { AxiosError } from "axios";
import type { AxiosAdapter, InternalAxiosRequestConfig } from "axios";

import api from "../api";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";

function forbidden(config: InternalAxiosRequestConfig): AxiosError {
  return new AxiosError("Forbidden", "ERR_BAD_RESPONSE", config, undefined, {
    data: {
      message: "Workspace access denied.",
    },
    status: 403,
    statusText: "Forbidden",
    headers: {},
    config,
  });
}

describe("API authorization error handling", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    vi.clearAllMocks();
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it("does not expire the session or retry a forbidden deletion", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    let deletionAttempts = 0;

    const adapter: AxiosAdapter = async (config) => {
      if (
        config.url === "/customers/7" &&
        config.method?.toLowerCase() === "delete"
      ) {
        deletionAttempts += 1;
        throw forbidden(config);
      }

      return harness.adapter(config);
    };

    api.defaults.adapter = adapter;

    try {
      await expect(api.delete("/customers/7")).rejects.toMatchObject({
        response: {
          status: 403,
        },
      });

      // The denied mutation must never be retried.
      expect(deletionAttempts).toBe(1);

      // Forbidden is not equivalent to session expiration.
      expect(listener).not.toHaveBeenCalled();

      // The same session can still make authorized requests.
      await expect(api.get("/customers")).resolves.toMatchObject({
        status: 200,
      });

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });

  it("preserves authentication after a forbidden read", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    let forbiddenRequests = 0;

    const adapter: AxiosAdapter = async (config) => {
      if (config.url === "/products") {
        forbiddenRequests += 1;
        throw forbidden(config);
      }

      return harness.adapter(config);
    };

    api.defaults.adapter = adapter;

    try {
      await expect(api.get("/products")).rejects.toMatchObject({
        response: {
          status: 403,
        },
      });

      expect(forbiddenRequests).toBe(1);
      expect(listener).not.toHaveBeenCalled();

      await expect(api.get("/auth/me")).resolves.toMatchObject({
        status: 200,
      });

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });
});
