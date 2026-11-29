import { afterEach, beforeEach, describe, expect, it } from "vitest";

import {
  accountSecurityActivityService,
} from "../accountSecurityActivityService";

import {
  createApiTestHarness,
  type ApiTestHarness,
} from "./apiTestAdapter";

import {
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

describe("Security activity API isolation", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it("uses the account-scoped security history endpoint", async () => {
    await accountSecurityActivityService.list();

    expect(harness.requests).toEqual([
      {
        method: "get",
        url: "/account/security-activity",
        csrf: undefined,
      },
    ]);
  });

  it("does not request a CSRF token for read-only history", async () => {
    await accountSecurityActivityService.list(2, 20);

    expect(harness.csrfRequests).toBe(0);
  });

  it("never sends a workspace selector", async () => {
    let workspaceHeader: unknown;

    const originalAdapter = harness.adapter;

    const { default: api } = await import("../api");

    api.defaults.adapter = async (config) => {
      workspaceHeader = config.headers.get("X-Workspace-Id");

      return originalAdapter(config);
    };

    await accountSecurityActivityService.list();

    expect(workspaceHeader).toBeUndefined();
  });
});
