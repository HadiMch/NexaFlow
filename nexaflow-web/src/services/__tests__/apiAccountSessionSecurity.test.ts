import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AxiosError } from "axios";

import api from "../api";
import { accountSessionService } from "../accountSessionService";
import { clearWorkspace } from "../workspaceSelection";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import {
  createApiTestHarness,
  type ApiTestHarness,
} from "./apiTestAdapter";

import {
  currentSession,
  otherSession,
} from "../../components/account/__tests__/accountSessionTestUtils";

describe("Account session API security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    clearWorkspace();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it("lists sessions without a workspace or CSRF token", async () => {
    await accountSessionService.list();

    expect(harness.requests).toContainEqual({
      method: "get",
      url: "/account/sessions",
      csrf: undefined,
    });
  });

  it("protects individual revocation with CSRF", async () => {
    await accountSessionService.revoke(otherSession);

    expect(harness.requests).toContainEqual({
      method: "delete",
      url: `/account/sessions/${otherSession.id}`,
      csrf: "csrf-token-1",
    });
  });

  it("protects bulk revocation with CSRF", async () => {
    await accountSessionService.revokeOthers();

    expect(harness.requests).toContainEqual({
      method: "post",
      url: "/account/sessions/revoke-others",
      csrf: "csrf-token-1",
    });
  });

  it("never attaches workspace headers to session endpoints", async () => {
    api.defaults.adapter = async (config) => {
      if (config.url?.startsWith("/account/sessions")) {
        expect(
          config.headers.get("X-Workspace-Id"),
        ).toBeUndefined();
      }

      return harness.adapter(config);
    };

    await accountSessionService.list();
    await accountSessionService.revoke(otherSession);
    await accountSessionService.revokeOthers();
  });

  it("does not expire the current session after remote revocation", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    try {
      await accountSessionService.revoke(otherSession);

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });

  it("does not expire the current session after bulk revocation", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    try {
      await accountSessionService.revokeOthers();

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });

  it("notifies expiration after successful current-session revocation", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    try {
      await accountSessionService.revoke(currentSession);

      expect(listener).toHaveBeenCalledOnce();
    } finally {
      unsubscribe();
    }
  });

  it("does not report local expiration after a failed revocation", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    api.defaults.adapter = async (config) => {
      if (config.method === "delete") {
        throw new AxiosError("Request failed");
      }

      return harness.adapter(config);
    };

    try {
      await expect(
        accountSessionService.revoke(currentSession),
      ).rejects.toThrow();

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });
});
