import { clearAccountSession } from "../apiSecurity/accountSessionSelection";
import type { AxiosAdapter } from "axios";
import api, { clearCsrfToken } from "../api";

import { clearWorkspace, initializeWorkspace } from "../workspaceSelection";

export const TEST_WORKSPACE_ID = "11111111-1111-4111-8111-111111111111";

export interface RecordedApiRequest {
  method: string;
  url: string;
  csrf: string | undefined;
}

export interface ApiTestHarness {
  requests: RecordedApiRequest[];
  adapter: AxiosAdapter;
  readonly csrfRequests: number;
  restore: () => void;
}

export function createApiTestHarness(): ApiTestHarness {
  const originalAdapter = api.defaults.adapter;

  const requests: RecordedApiRequest[] = [];
  let csrfRequests = 0;

  clearAccountSession();
  clearCsrfToken();
  clearWorkspace();

  initializeWorkspace({
    id: "test-user",
        sessionId: "1234567890abcdef1234567890abcdef",
    email: "test@example.com",
    workspaces: [
      {
        id: TEST_WORKSPACE_ID,
        name: "Test Workspace",
        role: "Owner",
      },
    ],
  });

  const adapter: AxiosAdapter = async (config) => {
    const method = (config.method ?? "get").toLowerCase();
    const url = config.url ?? "";

    requests.push({
      method,
      url,
      csrf: config.headers.get("X-CSRF-TOKEN")?.toString(),
    });

    let data: unknown = {};

    if (url === "/auth/csrf") {
      csrfRequests += 1;

      data = {
        token: `csrf-token-${csrfRequests}`,
      };
    }

    if (url === "/auth/login" || url === "/auth/me") {
      data = {
        id: "test-user",
        sessionId: "1234567890abcdef1234567890abcdef",
        email: "test@example.com",
        workspaces: [],
      };
    }

    return {
      data,
      status: 200,
      statusText: "OK",
      headers: {},
      config,
    };
  };

  api.defaults.adapter = adapter;

  return {
    requests,
    adapter,

    get csrfRequests() {
      return csrfRequests;
    },

    restore() {
      api.defaults.adapter = originalAdapter;
      clearAccountSession();
      clearCsrfToken();
      clearWorkspace();
    },
  };
}
