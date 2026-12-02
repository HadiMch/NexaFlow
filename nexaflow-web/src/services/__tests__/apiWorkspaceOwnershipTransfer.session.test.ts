import { afterEach, beforeEach, describe, expect, it } from "vitest";
import axios from "axios";

import api from "../api";
import { selectAccountSession } from "../apiSecurity/accountSessionSelection";
import { workspaceOwnershipTransferService as service } from "../workspaceOwnershipTransferService";

import {
  createApiTestHarness,
  type ApiTestHarness,
  TEST_WORKSPACE_ID,
} from "./apiTestAdapter";

const first = "11111111111111111111111111111111";
const second = "22222222222222222222222222222222";

describe("ownership transfer account isolation", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    harness = createApiTestHarness();
    selectAccountSession(first);
  });

  afterEach(() => {
    harness.restore();
  });

  it.each(["read", "issue", "accept", "decline", "cancel"])(
    "rejects an outdated account response for %s",
    async (operation) => {
      api.defaults.adapter = async (config) => {
        const response = await harness.adapter(config);

        if (config.url?.includes("ownership-transfers")) {
          selectAccountSession(second);
        }

        return response;
      };

      const execute = () => {
        switch (operation) {
          case "read":
            return service.getPending(TEST_WORKSPACE_ID);
          case "issue":
            return service.issue(
              TEST_WORKSPACE_ID, "recipient", "password",
            );
          case "accept":
            return service.accept("transfer", "password");
          case "decline":
            return service.decline("transfer");
          default:
            return service.cancel(TEST_WORKSPACE_ID, "transfer");
        }
      };

      const error = await execute().then(
        () => null,
        (failure: unknown) => failure,
      );

      expect(axios.isCancel(error)).toBe(true);

      expect(harness.requests.filter(
        (request) => request.url.includes("ownership-transfers"),
      )).toHaveLength(1);
    },
  );
});
