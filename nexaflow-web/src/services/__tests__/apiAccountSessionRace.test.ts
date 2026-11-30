import axios, { AxiosError } from "axios";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { registerApiInterceptors } from "../apiSecurity/apiInterceptors";
import { clearCsrfToken } from "../apiSecurity/csrfService";
import {
  clearAccountSession,
  selectAccountSession,
} from "../apiSecurity/accountSessionSelection";
import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

const FIRST = "1234567890abcdef1234567890abcdef";
const SECOND = "abcdef1234567890abcdef1234567890";

function deferred() {
  let resolve!: () => void;

  const promise = new Promise<void>((complete) => {
    resolve = complete;
  });

  return { promise, resolve };
}

describe("account session request races", () => {
  beforeEach(() => {
    clearAccountSession();
    clearCsrfToken();
    resetSessionExpiration();
  });

  afterEach(() => {
    clearAccountSession();
    clearCsrfToken();
    resetSessionExpiration();
  });

  it.each([false, true])(
    "rejects an outdated successful response (switch back: %s)",
    async (switchBack) => {
      const started = deferred();
      const release = deferred();

      const api = axios.create({
        adapter: async (config) => {
          started.resolve();
          await release.promise;

          return {
            data: {},
            status: 200,
            statusText: "OK",
            headers: {},
            config,
          };
        },
      });

      registerApiInterceptors(api);

      selectAccountSession(FIRST);

      const pending = api.get("/account/profile");

      const assertion = expect(pending).rejects.toMatchObject({
        code: "ERR_CANCELED",
      });

      await started.promise;

      selectAccountSession(SECOND);

      if (switchBack) {
        selectAccountSession(FIRST);
      }

      release.resolve();

      await assertion;
    },
  );

  it("does not expire a newer session after an outdated 401", async () => {
    const started = deferred();
    const release = deferred();
    const listener = vi.fn();
    const unsubscribe = onSessionExpired(listener);

    const api = axios.create({
      adapter: async (config) => {
        started.resolve();
        await release.promise;

        throw new AxiosError(
          "Unauthorized",
          "ERR_BAD_RESPONSE",
          config,
          undefined,
          {
            data: {},
            status: 401,
            statusText: "Unauthorized",
            headers: {},
            config,
          },
        );
      },
    });

    registerApiInterceptors(api);

    try {
      selectAccountSession(FIRST);

      const pending = api.get("/account/profile");
      const assertion = expect(pending).rejects.toBeInstanceOf(AxiosError);

      await started.promise;

      selectAccountSession(SECOND);
      release.resolve();

      await assertion;

      expect(listener).not.toHaveBeenCalled();
    } finally {
      unsubscribe();
    }
  });
});
