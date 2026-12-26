import { afterEach, describe, expect, it } from "vitest";

import api from "../api";
import { accountProfilePhotoService } from "../accountProfilePhotoService";
import { createApiTestHarness } from "./apiTestAdapter";
import {
  selectAccountSession,
} from "../apiSecurity/accountSessionSelection";

const FIRST_SESSION = "1234567890abcdef1234567890abcdef";
const SECOND_SESSION = "abcdef1234567890abcdef1234567890";

describe("Profile photo account isolation", () => {
  let harness: ReturnType<typeof createApiTestHarness> | undefined;

  afterEach(() => {
    harness?.restore();
    harness = undefined;
  });

  it("rejects a photo response after switching accounts", async () => {
    harness = createApiTestHarness();
    const currentHarness = harness;

    selectAccountSession(FIRST_SESSION);

    let markStarted!: () => void;
    let releaseRequest!: () => void;

    const started = new Promise<void>((resolve) => {
      markStarted = resolve;
    });

    const release = new Promise<void>((resolve) => {
      releaseRequest = resolve;
    });

    api.defaults.adapter = async (config) => {
      if (config.url === "/account/profile/photo") {
        markStarted();

        await release;

        const response = await currentHarness.adapter(config);

        return {
          ...response,
          data: new Blob(["previous account photo"], {
            type: "image/jpeg",
          }),
        };
      }

      return currentHarness.adapter(config);
    };

    const pending = accountProfilePhotoService.get();

    const rejected = expect(pending).rejects.toMatchObject({
      code: "ERR_CANCELED",
    });

    await started;

    selectAccountSession(SECOND_SESSION);

    releaseRequest();

    await rejected;
  });
});
