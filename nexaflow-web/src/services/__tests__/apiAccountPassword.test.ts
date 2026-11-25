import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { AxiosError } from "axios";

import api from "../api";
import { accountService } from "../accountService";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import { clearWorkspace } from "../workspaceSelection";

import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";

const ENDPOINT = "/account/change-password";

const credentials = {
  currentPassword: "CurrentPassword!2026",
  newPassword: "NewSecurePassword!2026",
  confirmNewPassword: "NewSecurePassword!2026",
};

describe("Account password API security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it("requires CSRF but not an active workspace", async () => {
    clearWorkspace();

    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        expect(config.headers.get("X-Workspace-Id")).toBeUndefined();

        expect(config.headers.get("X-CSRF-TOKEN")).toBe("csrf-token-1");
      }

      return harness.adapter(config);
    };

    await accountService.changePassword(credentials);

    expect(harness.requests).toContainEqual({
      method: "post",
      url: ENDPOINT,
      csrf: "csrf-token-1",
    });
  });

  it("terminates the session after a successful password change", async () => {
    const listener = vi.fn();

    const unsubscribe = onSessionExpired(listener);

    try {
      await accountService.changePassword(credentials);

      expect(listener).toHaveBeenCalledOnce();

      expect(
        harness.requests.some((request) => request.url === "/auth/logout"),
      ).toBe(false);
    } finally {
      unsubscribe();
    }
  });

  it.each([400, 403, 409, 429, 500])(
    "preserves the session after HTTP %i",
    async (status) => {
      const listener = vi.fn();
      const unsubscribe = onSessionExpired(listener);

      let attempts = 0;

      api.defaults.adapter = async (config) => {
        if (config.url === ENDPOINT) {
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
          accountService.changePassword(credentials),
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

  it("does not terminate a newer session after an outdated response", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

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

    try {
      const pending = accountService.changePassword(credentials);

      const rejection = expect(pending).rejects.toMatchObject({
        code: "ERR_CANCELED",
      });

      await started;

      resetSessionExpiration();

      release();

      await rejection;

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });
});
