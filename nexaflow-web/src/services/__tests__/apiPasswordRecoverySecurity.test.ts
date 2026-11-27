import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { AxiosError } from "axios";

import api from "../api";
import { passwordRecoveryService } from "../passwordRecoveryService";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import { clearWorkspace } from "../workspaceSelection";

import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";

const credentials = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "synthetic-verification-token",
  newPassword: "SecureRecoveryPassword!2026",
  confirmNewPassword: "SecureRecoveryPassword!2026",
};

describe("Password recovery API security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it("protects both recovery endpoints with CSRF without a workspace", async () => {
    clearWorkspace();

    api.defaults.adapter = async (config) => {
      if (config.url?.startsWith("/account/password-reset/")) {
        expect(config.headers.get("X-Workspace-Id")).toBeUndefined();
        expect(config.headers.get("X-CSRF-TOKEN")).toBe("csrf-token-1");
      }

      return harness.adapter(config);
    };

    await passwordRecoveryService.requestPasswordReset({
      email: "test@example.com",
    });

    await passwordRecoveryService.confirmPasswordReset(credentials);

    expect(harness.requests).toContainEqual({
      method: "post",
      url: "/account/password-reset/request",
      csrf: "csrf-token-1",
    });

    expect(harness.requests).toContainEqual({
      method: "post",
      url: "/account/password-reset/confirm",
      csrf: "csrf-token-1",
    });
  });

  it("does not automatically terminate the current session after recovery", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    api.defaults.adapter = async (config) => {
      if (config.url === "/account/password-reset/confirm") {
        return {
          data: {
            message: "Password reset successfully.",
            requiresReauthentication: true,
          },
          status: 200,
          statusText: "OK",
          headers: {},
          config,
        };
      }

      return harness.adapter(config);
    };

    try {
      await passwordRecoveryService.confirmPasswordReset(credentials);

      expect(listener).not.toHaveBeenCalled();

      expect(
        harness.requests.some((item) => item.url === "/auth/logout"),
      ).toBe(false);
    } finally {
      unsubscribe();
    }
  });

  it.each([400, 401, 403, 409, 429, 500, 503])(
    "does not retry or terminate the session after HTTP %i",
    async (status) => {
      const listener = vi.fn();
      const unsubscribe = onSessionExpired(listener);

      let attempts = 0;

      api.defaults.adapter = async (config) => {
        if (config.url === "/account/password-reset/confirm") {
          attempts += 1;

          throw new AxiosError(
            "Rejected",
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

        return harness.adapter(config);
      };

      try {
        await expect(
          passwordRecoveryService.confirmPasswordReset(credentials),
        ).rejects.toMatchObject({
          response: { status },
        });

        expect(attempts).toBe(1);
        expect(listener).not.toHaveBeenCalled();
      } finally {
        unsubscribe();
      }
    },
  );
});
