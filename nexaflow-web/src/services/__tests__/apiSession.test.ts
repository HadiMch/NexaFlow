import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { vi } from "vitest";
import { AxiosError } from "axios";
import api from "../api";
import { authService } from "../authService";
import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";

describe("API authentication session security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it("fetches a fresh CSRF token after login", async () => {
    await api.post("/customers", { name: "Before login" });

    expect(harness.csrfRequests).toBe(1);

    const user = await authService.login({
      email: "test@example.com",
      password: "TestPassword!2026",
    });

    if (!("id" in user)) {
      throw new Error("Expected authenticated user, not MFA challenge.");
    }

    expect(user.id).toBe("test-user");

    const loginRequest = harness.requests.find(
      (request) => request.url === "/auth/login",
    );

    expect(loginRequest?.csrf).toBe("csrf-token-1");

    await api.post("/customers", { name: "After login" });

    expect(harness.csrfRequests).toBe(2);
    expect(harness.requests.at(-1)?.csrf).toBe("csrf-token-2");
  });

  it("refreshes the CSRF token after logout", async () => {
    await api.post("/customers", { name: "Before logout" });

    expect(harness.csrfRequests).toBe(1);

    await authService.logout();

    const logoutRequest = harness.requests.find(
      (request) => request.url === "/auth/logout",
    );

    expect(logoutRequest?.csrf).toBe("csrf-token-1");

    await api.post("/customers", { name: "After logout" });

    expect(harness.csrfRequests).toBe(2);
    expect(harness.requests.at(-1)?.csrf).toBe("csrf-token-2");
  });

  it("discards the cached CSRF token after a 401 response", async () => {
    await api.post("/customers", { name: "Before expiry" });

    expect(harness.csrfRequests).toBe(1);

    api.defaults.adapter = async (config) => {
      if (config.url === "/auth/me") {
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
      }

      return harness.adapter(config);
    };

    await expect(authService.getCurrentUser()).rejects.toBeInstanceOf(
      AxiosError,
    );

    await api.post("/customers", { name: "After expiry" });

    expect(harness.csrfRequests).toBe(2);
    expect(harness.requests.at(-1)?.csrf).toBe("csrf-token-2");
  });

  it("discards a CSRF token rejected by the server", async () => {
    let rejectNextMutation = true;

    api.defaults.adapter = async (config) => {
      if (config.url === "/customers" && rejectNextMutation) {
        rejectNextMutation = false;

        throw new AxiosError(
          "Bad Request",
          "ERR_BAD_RESPONSE",
          config,
          undefined,
          {
            data: {
              message: "Invalid or missing CSRF token.",
            },
            status: 400,
            statusText: "Bad Request",
            headers: {},
            config,
          },
        );
      }

      return harness.adapter(config);
    };

    await expect(
      api.post("/customers", { name: "Rejected" }),
    ).rejects.toBeInstanceOf(AxiosError);

    expect(harness.csrfRequests).toBe(1);

    await api.post("/customers", { name: "Next request" });

    expect(harness.csrfRequests).toBe(2);
    expect(harness.requests.at(-1)?.csrf).toBe("csrf-token-2");
  });


  it("sends a POST request to the backend before completing logout", async () => {
    const postSpy = vi.spyOn(api, "post");

    try {
      await authService.logout();

      expect(postSpy).toHaveBeenCalledWith("/auth/logout");

      const logoutRequests = harness.requests.filter(
        (request) => request.url === "/auth/logout",
      );

      expect(logoutRequests).toHaveLength(1);
      expect(logoutRequests[0].method?.toLowerCase()).toBe("post");
      expect(logoutRequests[0].csrf).toBeTruthy();
    } finally {
      postSpy.mockRestore();
    }
  });

  it("propagates a rejected server logout without reporting success", async () => {
    const originalAdapter = api.defaults.adapter;

    api.defaults.adapter = async (config) => {
      if (config.url === "/auth/logout") {
        throw new AxiosError(
          "Logout rejected",
          "ERR_BAD_RESPONSE",
          config,
          undefined,
          {
            data: { message: "Logout rejected" },
            status: 500,
            statusText: "Internal Server Error",
            headers: {},
            config,
          },
        );
      }

      return harness.adapter(config);
    };

    try {
      await expect(authService.logout()).rejects.toBeInstanceOf(AxiosError);
    } finally {
      api.defaults.adapter = originalAdapter;
    }
  });

});
