import { AxiosError } from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { accountSessionService } from "../accountSessionService";
import { broadcastSessionEnd } from "../sessionBroadcast";

import {
  resetSessionExpiration,
  onSessionExpired,
} from "../apiSecurity/sessionEvents";

import {
  createApiTestHarness,
  type ApiTestHarness,
} from "./apiTestAdapter";

import {
  currentSession,
  otherSession,
} from "../../components/account/__tests__/accountSessionTestUtils";

vi.mock("../sessionBroadcast", () => ({
  broadcastSessionEnd: vi.fn(),
}));

describe("account session revocation broadcasts", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    vi.clearAllMocks();
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it("broadcasts after successful remote revocation", async () => {
    await accountSessionService.revoke(otherSession);

    expect(broadcastSessionEnd).toHaveBeenCalledOnce();
  });

  it("broadcasts after successful bulk revocation", async () => {
    await accountSessionService.revokeOthers();

    expect(broadcastSessionEnd).toHaveBeenCalledOnce();
  });

  it("does not directly broadcast current-session expiration", async () => {
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    try {
      await accountSessionService.revoke(currentSession);

      expect(listener).toHaveBeenCalledOnce();
      expect(broadcastSessionEnd).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });

  it("does not broadcast after listing sessions", async () => {
    await accountSessionService.list();

    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it.each(["delete", "post"])(
    "does not broadcast after a failed %s mutation",
    async (method) => {
      api.defaults.adapter = async (config) => {
        if (
          config.method === method &&
          config.url?.startsWith("/account/sessions")
        ) {
          throw new AxiosError("Request failed");
        }

        return harness.adapter(config);
      };

      const request = method === "delete"
        ? accountSessionService.revoke(otherSession)
        : accountSessionService.revokeOthers();

      await expect(request).rejects.toThrow();

      expect(broadcastSessionEnd).not.toHaveBeenCalled();
    },
  );
});
