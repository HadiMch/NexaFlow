import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { AxiosAdapter } from "axios";
import api from "../api";
import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";

describe("API CSRF request security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  it("does not fetch CSRF tokens for safe GET requests", async () => {
    await api.get("/customers");

    expect(harness.csrfRequests).toBe(0);

    expect(harness.requests).toEqual([
      {
        method: "get",
        url: "/customers",
        csrf: undefined,
      },
    ]);
  });

  it("attaches CSRF tokens to all mutation methods", async () => {
    await api.post("/customers", { name: "Test" });
    await api.put("/customers/1", { name: "Updated" });
    await api.patch("/customers/1", { name: "Changed" });
    await api.delete("/customers/1");

    expect(harness.csrfRequests).toBe(1);

    const mutations = harness.requests.filter(
      (request) => request.url !== "/auth/csrf",
    );

    expect(mutations.map((request) => request.method)).toEqual([
      "post",
      "put",
      "patch",
      "delete",
    ]);

    for (const mutation of mutations) {
      expect(mutation.csrf).toBe("csrf-token-1");
    }
  });

  it("shares one CSRF request across concurrent mutations", async () => {
    await Promise.all([
      api.post("/customers", { name: "First" }),
      api.post("/customers", { name: "Second" }),
      api.delete("/customers/1"),
    ]);

    expect(harness.csrfRequests).toBe(1);

    const mutations = harness.requests.filter(
      (request) =>
        request.url === "/customers" || request.url === "/customers/1",
    );

    expect(mutations).toHaveLength(3);

    for (const mutation of mutations) {
      expect(mutation.csrf).toBe("csrf-token-1");
    }
  });

  it("blocks mutations when the server returns an empty CSRF token", async () => {
    const adapter: AxiosAdapter = vi.fn(async (config) => ({
      data: { token: "" },
      status: 200,
      statusText: "OK",
      headers: {},
      config,
    }));

    api.defaults.adapter = adapter;

    await expect(
      api.post("/customers", { name: "Must not submit" }),
    ).rejects.toThrow("The server returned an invalid CSRF token.");

    expect(adapter).toHaveBeenCalledTimes(1);

    const request = vi.mocked(adapter).mock.calls[0]?.[0];

    expect(request?.url).toBe("/auth/csrf");
  });
});
