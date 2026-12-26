import { afterEach, beforeEach, describe, expect, it } from "vitest";

import api from "../api";
import { clearWorkspace } from "../workspaceSelection";

import {
  createApiTestHarness,
  type ApiTestHarness,
} from "./apiTestAdapter";

const invitationId = "22222222-2222-4222-8222-222222222222";
const token = "A".repeat(43);

describe("Invitation API workspace isolation", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it.each(["preview", "respond"])(
    "allows %s without an active workspace while retaining CSRF",
    async (operation) => {
      clearWorkspace();

      const endpoint =
        `/workspace-invitations/${invitationId}/${operation}`;

      let workspaceHeader: unknown;
      let csrfHeader: unknown;

      api.defaults.adapter = async (config) => {
        if (config.url === endpoint) {
          workspaceHeader =
            config.headers.get("X-Workspace-Id");

          csrfHeader =
            config.headers.get("X-CSRF-TOKEN");
        }

        return harness.adapter(config);
      };

      await api.post(endpoint, { token, accept: true });

      expect(workspaceHeader).toBeUndefined();
      expect(csrfHeader).toBeTruthy();

      expect(harness.requests.some(
        (request) => request.url === endpoint,
      )).toBe(true);
    },
  );

  it("does not exempt unrelated business requests", async () => {
    clearWorkspace();

    await expect(api.get("/customers"))
      .rejects.toThrow("An active workspace is required.");

    expect(harness.requests).toHaveLength(0);
  });

  it("does not exempt owner management requests", async () => {
    clearWorkspace();

    await expect(api.get("/workspaces/example/invitations"))
      .rejects.toThrow("An active workspace is required.");

    expect(harness.requests).toHaveLength(0);
  });
});
