import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError } from "axios";

import api from "../api";
import { accountRegistrationService } from "../accountRegistrationService";

import {
  selectAccountSession,
  getSelectedAccountSession,
} from "../apiSecurity/accountSessionSelection";

import {
  getWorkspaceId,
} from "../workspaceSelection";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import {
  onWorkspaceAccessDenied,
} from "../apiSecurity/workspaceAccessEvents";

import {
  createApiTestHarness,
  TEST_WORKSPACE_ID,
  type ApiTestHarness,
} from "./apiTestAdapter";

const sessionId = "1234567890abcdef1234567890abcdef";

describe("registration with an existing authenticated session", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
    selectAccountSession(sessionId);
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it("preserves session-bound CSRF without workspace headers", async () => {
    api.defaults.adapter = async (config) => {
      expect(
        config.headers.get("X-Account-Session"),
      ).toBe(sessionId);

      expect(
        config.headers.get("X-Workspace-Id"),
      ).toBeUndefined();

      if (config.method === "post") {
        expect(
          config.headers.get("X-CSRF-TOKEN"),
        ).toBe("csrf-token-1");
      }

      return harness.adapter(config);
    };

    await accountRegistrationService.register({
      email: "new@example.com",
      password: "StrongPassword123!",
      confirmPassword: "StrongPassword123!",
      workspaceName: "New Workspace",
    });

    await accountRegistrationService.confirm({
      requestId: "12345678-1234-1234-1234-123456789abc",
      token: "A".repeat(43),
      password: "StrongPassword123!",
    });

    await accountRegistrationService.resend({
      email: "new@example.com",
    });

    expect(harness.csrfRequests).toBe(1);
    expect(getSelectedAccountSession()).toBe(sessionId);
    expect(getWorkspaceId()).toBe(TEST_WORKSPACE_ID);
  });

  it.each([401, 403, 409, 429, 503])(
    "preserves the active account and workspace after HTTP %i",
    async (status) => {
      const expired = vi.fn();
      const denied = vi.fn();

      const unsubscribeExpired = onSessionExpired(expired);
      const unsubscribeDenied = onWorkspaceAccessDenied(denied);

      api.defaults.adapter = async (config) => {
        if (config.url === "/auth/register/resend") {
          throw new AxiosError(
            "Rejected",
            "ERR_BAD_RESPONSE",
            config,
            undefined,
            {
              status,
              statusText: "Rejected",
              data: {},
              headers: {},
              config,
            },
          );
        }

        return harness.adapter(config);
      };

      try {
        await expect(
          accountRegistrationService.resend({
            email: "new@example.com",
          }),
        ).rejects.toMatchObject({
          response: { status },
        });

        expect(expired).not.toHaveBeenCalled();
        expect(denied).not.toHaveBeenCalled();
        expect(getSelectedAccountSession()).toBe(sessionId);
        expect(getWorkspaceId()).toBe(TEST_WORKSPACE_ID);
      } finally {
        unsubscribeExpired();
        unsubscribeDenied();
      }
    },
  );
});
