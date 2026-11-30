import { clearWorkspace, initializeWorkspace } from "../workspaceSelection";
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

function createClient() {
  const requests: {
    url: string;
    session: string | undefined;
    csrf: string | undefined;
  }[] = [];

  let csrfRequests = 0;

  const api = axios.create({
    adapter: async (config) => {
      requests.push({
        url: config.url ?? "",
        session: config.headers.get(ACCOUNT_SESSION_HEADER)?.toString(),
        csrf: config.headers.get("X-CSRF-TOKEN")?.toString(),
      });

      const data =
        config.url === "/auth/csrf"
          ? { token: `csrf-${++csrfRequests}` }
          : {};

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

  return { api, requests };
}

describe("API account session selection", () => {
  beforeEach(() => {
    clearAccountSession();
    clearCsrfToken();
    clearWorkspace();

    initializeWorkspace({
      sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
      email: "test@example.com",
      workspaces: [
        {
          id: "11111111-1111-4111-8111-111111111111",
          name: "Test Workspace",
          role: "Owner",
        },
      ],
    });
  });

  afterEach(() => {
    clearAccountSession();
    clearCsrfToken();
    clearWorkspace();
  });

  it("omits the session header for anonymous requests", async () => {
    const { api, requests } = createClient();

    await api.get("/auth/me");

    expect(requests[0].session).toBeUndefined();
  });

  it("sends the selected session identifier", async () => {
    const { api, requests } = createClient();

    selectAccountSession(FIRST);

    await api.get("/auth/me");

    expect(requests[0].session).toBe(FIRST);
  });

  it("updates the header when selection changes", async () => {
    const { api, requests } = createClient();

    selectAccountSession(FIRST);
    await api.get("/auth/me");

    selectAccountSession(SECOND);
    await api.get("/auth/me");

    expect(requests.map((request) => request.session))
      .toEqual([FIRST, SECOND]);
  });

  it("removes a caller-provided selector when anonymous", async () => {
    const { api, requests } = createClient();

    await api.get("/auth/me", {
      headers: { [ACCOUNT_SESSION_HEADER]: FIRST },
    });

    expect(requests[0].session).toBeUndefined();
  });

  it("uses the selected session for CSRF and mutation requests", async () => {
    const { api, requests } = createClient();

    selectAccountSession(FIRST);

    await api.post("/customers", {});

    expect(requests[0].session).toBe(FIRST);
    expect(requests[1].session).toBe(FIRST);
    expect(requests[1].csrf).toBe("csrf-1");
  });

  it("does not reuse CSRF tokens across selected sessions", async () => {
    const { api, requests } = createClient();

    selectAccountSession(FIRST);
    await api.post("/customers", {});

    selectAccountSession(SECOND);
    await api.post("/customers", {});

    expect(requests.filter((request) =>
      request.url === "/auth/csrf")).toHaveLength(2);

    expect(requests.at(-1)?.session).toBe(SECOND);
    expect(requests.at(-1)?.csrf).toBe("csrf-2");
  });

  it("does not reuse authenticated CSRF tokens after clearing selection", async () => {
    const { api, requests } = createClient();

    selectAccountSession(FIRST);
    await api.post("/customers", {});

    clearAccountSession();
    await api.post("/customers", {});

    expect(requests.at(-1)?.session).toBeUndefined();
    expect(requests.at(-1)?.csrf).toBe("csrf-2");
  });
});
