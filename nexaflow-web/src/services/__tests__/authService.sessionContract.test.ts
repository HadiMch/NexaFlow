import { afterEach, beforeEach, describe, expect, it } from "vitest";
import api from "../api";
import { authService } from "../authService";
import { createApiTestHarness, type ApiTestHarness } from "./apiTestAdapter";
import {
  clearAccountSession,
  getSelectedAccountSession,
  selectAccountSession,
} from "../apiSecurity/accountSessionSelection";

const FIRST = "1234567890abcdef1234567890abcdef";
const SECOND = "abcdef1234567890abcdef1234567890";

describe("authentication session contract", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    harness = createApiTestHarness();
  });

  afterEach(() => {
    harness.restore();
  });

  function respondWithSession(sessionId: unknown) {
    api.defaults.adapter = async (config) => {
      if (
        config.url !== "/auth/login" &&
        config.url !== "/auth/me"
      ) {
        return harness.adapter(config);
      }

      return {
        data: {
          id: "test-user",
          email: "test@example.com",
          sessionId,
          workspaces: [],
        },
        status: 200,
        statusText: "OK",
        headers: {},
        config,
      };
    };
  }

  it.each([
    undefined,
    null,
    "",
    "invalid",
    FIRST.toUpperCase(),
    "00000000000000000000000000000000",
  ])("rejects invalid login session %s", async (sessionId) => {
    respondWithSession(sessionId);

    await expect(authService.login({
      email: "test@example.com",
      password: "TestPassword!2026",
    })).rejects.toThrow("invalid session identifier");

    expect(getSelectedAccountSession()).toBeNull();
  });

  it("accepts a valid server-issued login identifier", async () => {
    respondWithSession(FIRST);

    const user = await authService.login({
      email: "test@example.com",
      password: "TestPassword!2026",
    });

    if (!("sessionId" in user)) {
      throw new Error("Expected authenticated user, not MFA challenge.");
    }

    expect(user.sessionId).toBe(FIRST);
  });

  it("does not activate a login before lifecycle approval", async () => {
    selectAccountSession(FIRST);
    respondWithSession(SECOND);

    await authService.login({
      email: "test@example.com",
      password: "TestPassword!2026",
    });

    expect(getSelectedAccountSession()).toBe(FIRST);
  });

  it("accepts the selected session during restoration", async () => {
    selectAccountSession(FIRST);
    respondWithSession(FIRST);

    await expect(authService.getCurrentUser())
      .resolves.toMatchObject({ sessionId: FIRST });
  });

  it("rejects an unexpected session substitution", async () => {
    selectAccountSession(FIRST);
    respondWithSession(SECOND);

    await expect(authService.getCurrentUser())
      .rejects.toThrow("unexpected account session");

    expect(getSelectedAccountSession()).toBe(FIRST);
  });

  it("rejects restoration without a selected session", async () => {
    clearAccountSession();
    respondWithSession(FIRST);

    await expect(authService.getCurrentUser())
      .rejects.toThrow("unexpected account session");
  });
});
