import { afterEach, describe, expect, it } from "vitest";
import api from "../api";

import { accountProfilePhotoService } from "../accountProfilePhotoService";
import { createApiTestHarness } from "./apiTestAdapter";

import {
  ACCOUNT_SESSION_HEADER,
  selectAccountSession,
} from "../apiSecurity/accountSessionSelection";

const SESSION = "1234567890abcdef1234567890abcdef";
const ENDPOINT = "/account/profile/photo";

describe("Profile photo API security", () => {
  let harness: ReturnType<typeof createApiTestHarness> | undefined;

  afterEach(() => {
    harness?.restore();
    harness = undefined;
  });

  it("uploads multipart data with account selection and CSRF protection", async () => {
    harness = createApiTestHarness();
    const currentHarness = harness;

    selectAccountSession(SESSION);

    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        expect(config.method).toBe("post");
        expect(config.data).toBeInstanceOf(FormData);

        const photo = config.data.get("photo");

        expect(photo).toBeInstanceOf(File);
        expect(photo.name).toBe("photo.png");

        expect(config.headers.get(ACCOUNT_SESSION_HEADER))
          .toBe(SESSION);

        expect(config.headers.get("X-CSRF-TOKEN"))
          .toBe("csrf-token-1");

        expect(config.headers.get("X-Workspace-Id"))
          .toBeUndefined();

        expect(config.headers.get("Content-Type"))
          .not.toBe("application/json");
      }

      return currentHarness.adapter(config);
    };

    await accountProfilePhotoService.upload(
      new File(["image"], "photo.png", { type: "image/png" }),
    );

    expect(currentHarness.csrfRequests).toBe(1);
  });

  it("retrieves photos as blobs using the selected account", async () => {
    harness = createApiTestHarness();
    const currentHarness = harness;

    selectAccountSession(SESSION);

    const image = new Blob(["image"], { type: "image/jpeg" });

    api.defaults.adapter = async (config) => {
      const response = await currentHarness.adapter(config);

      if (config.url === ENDPOINT) {
        expect(config.method).toBe("get");
        expect(config.responseType).toBe("blob");

        expect(config.headers.get(ACCOUNT_SESSION_HEADER))
          .toBe(SESSION);

        expect(config.headers.get("X-Workspace-Id"))
          .toBeUndefined();

        return { ...response, data: image };
      }

      return response;
    };

    expect(await accountProfilePhotoService.get()).toBe(image);

    expect(currentHarness.csrfRequests).toBe(0);
  });

  it("protects photo removal with account selection and CSRF", async () => {
    harness = createApiTestHarness();
    const currentHarness = harness;

    selectAccountSession(SESSION);

    api.defaults.adapter = async (config) => {
      if (config.url === ENDPOINT) {
        expect(config.method).toBe("delete");

        expect(config.headers.get(ACCOUNT_SESSION_HEADER))
          .toBe(SESSION);

        expect(config.headers.get("X-CSRF-TOKEN"))
          .toBe("csrf-token-1");

        expect(config.headers.get("X-Workspace-Id"))
          .toBeUndefined();
      }

      return currentHarness.adapter(config);
    };

    await accountProfilePhotoService.remove();

    expect(currentHarness.csrfRequests).toBe(1);
  });
});
