import axios from "axios";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import { registerApiInterceptors } from "../apiSecurity/apiInterceptors";
import { clearCsrfToken } from "../apiSecurity/csrfService";
import {
  ACCOUNT_SESSION_HEADER,
  clearAccountSession,
  selectAccountSession,
} from "../apiSecurity/accountSessionSelection";

const FIRST = "1234567890abcdef1234567890abcdef";
const SECOND = "abcdef1234567890abcdef1234567890";

function deferred() {
  let resolve!: () => void;

  const promise = new Promise<void>((complete) => {
    resolve = complete;
  });

  return { promise, resolve };
}

describe("account session CSRF races", () => {
  beforeEach(() => {
    clearAccountSession();
    clearCsrfToken();
  });

  afterEach(() => {
    clearAccountSession();
    clearCsrfToken();
  });

  it.each(["switch", "clear", "switch-back"] as const)(
    "rejects outdated CSRF preparation after %s",
    async (transition) => {
      const started = deferred();
      const release = deferred();

      let csrfRequests = 0;

      const mutations: {
        session: string | undefined;
        csrf: string | undefined;
      }[] = [];

      const api = axios.create({
        adapter: async (config) => {
          let data: unknown = {};

          if (config.url === "/auth/csrf") {
            const number = ++csrfRequests;

            if (number === 1) {
              started.resolve();
              await release.promise;
            }

            data = { token: `csrf-${number}` };
          } else {
            mutations.push({
              session: config.headers
                .get(ACCOUNT_SESSION_HEADER)?.toString(),
              csrf: config.headers
                .get("X-CSRF-TOKEN")?.toString(),
            });
          }

          return {
            data,
            status: 200,
            statusText: "OK",
            headers: {},
            config,
          };
        },
      });

      registerApiInterceptors(api);

      selectAccountSession(FIRST);

      const pending = api.post("/account/profile", {});
      const assertion = expect(pending).rejects.toBeDefined();

      await started.promise;

      if (transition === "clear") {
        clearAccountSession();
      } else {
        selectAccountSession(SECOND);

        if (transition === "switch-back") {
          selectAccountSession(FIRST);
        }
      }

      release.resolve();

      await assertion;

      expect(mutations).toHaveLength(0);

      await api.post("/account/profile", {});

      expect(csrfRequests).toBe(2);
      expect(mutations).toHaveLength(1);

      expect(mutations[0]).toEqual({
        session:
          transition === "clear"
            ? undefined
            : transition === "switch-back"
              ? FIRST
              : SECOND,
        csrf: "csrf-2",
      });
    },
  );
});
