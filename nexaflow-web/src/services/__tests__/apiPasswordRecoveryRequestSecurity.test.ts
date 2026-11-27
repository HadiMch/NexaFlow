import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError } from "axios";

import api from "../api";
import { passwordRecoveryService } from "../passwordRecoveryService";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import {
  createApiTestHarness,
  type ApiTestHarness,
} from "./apiTestAdapter";

describe("Password recovery request rejection security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it.each([400, 401, 403, 429, 500, 503])(
    "preserves authentication after HTTP %i",
    async (status) => {
      const listener = vi.fn();
      const unsubscribe = onSessionExpired(listener);

      let attempts = 0;

      api.defaults.adapter = async (config) => {
        if (config.url === "/account/password-reset/request") {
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
          passwordRecoveryService.requestPasswordReset({
            email: "test@example.com",
          }),
        ).rejects.toMatchObject({
          response: { status },
        });

        expect(listener).not.toHaveBeenCalled();
        expect(attempts).toBe(1);
      } finally {
        unsubscribe();
      }
    },
  );
});
