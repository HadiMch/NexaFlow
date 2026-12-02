import { afterEach, beforeEach, describe, expect, it } from "vitest";

import api from "../api";
import { clearWorkspace } from "../workspaceSelection";
import { selectAccountSession } from "../apiSecurity/accountSessionSelection";
import { workspaceOwnershipTransferService as service } from "../workspaceOwnershipTransferService";

import {
  createApiTestHarness,
  type ApiTestHarness,
} from "./apiTestAdapter";

const session = "1234567890abcdef1234567890abcdef";

describe("ownership transfer API security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    harness = createApiTestHarness();
    selectAccountSession(session);
  });

  afterEach(() => {
    harness.restore();
  });

  it.each(["accept", "decline"])(
    "allows %s without a CRM workspace but retains authentication",
    async (operation) => {
      clearWorkspace();

      const endpoint =
        `/workspace-ownership-transfers/transfer/${operation}`;

      let workspaceHeader: unknown;
      let sessionHeader: unknown;
      let csrfHeader: unknown;

      api.defaults.adapter = async (config) => {
        if (config.url === endpoint) {
          workspaceHeader = config.headers.get("X-Workspace-Id");
          sessionHeader = config.headers.get("X-Account-Session");
          csrfHeader = config.headers.get("X-CSRF-TOKEN");
        }

        return harness.adapter(config);
      };

      if (operation === "accept") {
        await service.accept("transfer", "ExamplePassword");
      } else {
        await service.decline("transfer");
      }

      expect(workspaceHeader).toBeUndefined();
      expect(sessionHeader).toBe(session);
      expect(csrfHeader).toBeTruthy();
    },
  );

  it.each([
    "/workspaces/id/ownership-transfers",
    "/workspaces/id/ownership-transfers/pending",
    "/workspaces/id/ownership-transfers/transfer/cancel",
    "/customers",
  ])("retains workspace protection for %s", async (endpoint) => {
    clearWorkspace();

    await expect(api.get(endpoint))
      .rejects.toThrow("An active workspace is required.");

    expect(harness.requests).toHaveLength(0);
  });
});
