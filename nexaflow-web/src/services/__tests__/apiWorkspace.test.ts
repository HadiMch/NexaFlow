import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { AxiosAdapter } from "axios";
import api from "../api";
import {
  clearWorkspace,
  initializeWorkspace,
  selectWorkspace,
} from "../workspaceSelection";

import {
  createApiTestHarness,
  TEST_WORKSPACE_ID,
  type ApiTestHarness,
} from "./apiTestAdapter";

describe("API workspace request isolation", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it("attaches the authorized workspace to business GET requests", async () => {
    let capturedWorkspace: string | undefined;

    const adapter: AxiosAdapter = async (config) => {
      capturedWorkspace = config.headers.get("X-Workspace-Id")?.toString();

      return harness.adapter(config);
    };

    api.defaults.adapter = adapter;

    await api.get("/customers");

    expect(capturedWorkspace).toBe(TEST_WORKSPACE_ID);
  });

  it("attaches the workspace to business mutations", async () => {
    let capturedWorkspace: string | undefined;

    const adapter: AxiosAdapter = async (config) => {
      if (config.url === "/customers") {
        capturedWorkspace = config.headers.get("X-Workspace-Id")?.toString();
      }

      return harness.adapter(config);
    };

    api.defaults.adapter = adapter;

    await api.post("/customers", {
      name: "Workspace customer",
    });

    expect(capturedWorkspace).toBe(TEST_WORKSPACE_ID);
  });

  it("blocks business requests when no workspace is active", async () => {
    clearWorkspace();

    await expect(api.get("/customers")).rejects.toThrow(
      "An active workspace is required.",
    );

    expect(harness.requests).toHaveLength(0);
  });

  it("does not attach workspace headers to authentication requests", async () => {
    let capturedWorkspace: string | undefined;

    const adapter: AxiosAdapter = async (config) => {
      if (config.url === "/auth/me") {
        capturedWorkspace = config.headers.get("X-Workspace-Id")?.toString();
      }

      return harness.adapter(config);
    };

    api.defaults.adapter = adapter;

    await api.get("/auth/me");

    expect(capturedWorkspace).toBeUndefined();

    // Authentication must remain accessible
    // even when no workspace is selected.
    clearWorkspace();

    initializeWorkspace({
      sessionId: "1234567890abcdef1234567890abcdef", id: "user-without-workspaces",
      email: "empty@example.com",
      workspaces: [],
    });

    await expect(api.get("/auth/me")).resolves.toBeDefined();
  });


it("blocks a mutation if the workspace changes while fetching CSRF", async () => {
  const secondWorkspaceId = "22222222-2222-4222-8222-222222222222";

  const user = {
    sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
    email: "test@example.com",
    workspaces: [
      {
        id: TEST_WORKSPACE_ID,
        name: "Workspace A",
        role: "Owner",
      },
      {
        id: secondWorkspaceId,
        name: "Workspace B",
        role: "Member",
      },
    ],
  };

  let releaseCsrf: (() => void) | undefined;
  let csrfStarted = false;

  const csrfGate = new Promise<void>((resolve) => {
    releaseCsrf = resolve;
  });

  api.defaults.adapter = async (config) => {
    if (config.url === "/auth/csrf") {
      csrfStarted = true;
      await csrfGate;
    }

    return harness.adapter(config);
  };

  const pendingMutation = api.post("/customers", {
    name: "Must not submit under another workspace",
  });

  await vi.waitFor(() => {
    expect(csrfStarted).toBe(true);
  });

  // Change the workspace while the mutation
  // is waiting for the CSRF response.
  selectWorkspace(user, secondWorkspaceId);

  releaseCsrf?.();

  await expect(pendingMutation).rejects.toMatchObject({
    name: "StaleWorkspaceRequestError",
    message: "The active workspace changed during this request.",
  });

  // Only the CSRF request reached the mock adapter.
  expect(
    harness.requests.filter((request) => request.url === "/customers"),
  ).toHaveLength(0);
});

    it("rejects a response from a previous workspace", async () => {
    const secondWorkspaceId = "22222222-2222-4222-8222-222222222222";

    const user = {
        sessionId: "1234567890abcdef1234567890abcdef", id: "test-user",
        email: "test@example.com",
        workspaces: [
        {
            id: TEST_WORKSPACE_ID,
            name: "Workspace A",
            role: "Owner",
        },
        {
            id: secondWorkspaceId,
            name: "Workspace B",
            role: "Member",
        },
        ],
    };

    let releaseResponse: (() => void) | undefined;
    let requestStarted = false;

    const responseGate = new Promise<void>((resolve) => {
        releaseResponse = resolve;
    });

    api.defaults.adapter = async (config) => {
        if (config.url === "/customers") {
        requestStarted = true;
        await responseGate;
        }

        return harness.adapter(config);
    };

    const pendingRequest = api.get("/customers");

    await vi.waitFor(() => {
        expect(requestStarted).toBe(true);
    });

    // Request started in Workspace A.
    // User switches to Workspace B before it resolves.
    selectWorkspace(user, secondWorkspaceId);

    releaseResponse?.();

    await expect(pendingRequest).rejects.toMatchObject({
      name: "StaleWorkspaceRequestError",
      message: "The active workspace changed during this request.",
    });
 });

});
