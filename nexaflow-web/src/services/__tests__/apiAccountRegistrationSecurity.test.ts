import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi,
} from "vitest";

import { AxiosError } from "axios";

import api from "../api";
import { accountRegistrationService } from "../accountRegistrationService";

import {
  onSessionExpired,
  resetSessionExpiration,
} from "../apiSecurity/sessionEvents";

import { clearWorkspace } from "../workspaceSelection";

import {
  createApiTestHarness,
  type ApiTestHarness,
} from "./apiTestAdapter";

const registration = {
  email: "person@example.com",
  password: "StrongPassword123!",
  confirmPassword: "StrongPassword123!",
  workspaceName: "My Workspace",
};

const confirmation = {
  requestId: "12345678-1234-1234-1234-123456789abc",
  token: "synthetic-verification-token",
  password: registration.password,
};

const operations = [
  {
    endpoint: "/auth/register",
    execute: () =>
      accountRegistrationService.register(registration),
  },
  {
    endpoint: "/auth/register/with-photo",
    execute: () =>
      accountRegistrationService.register({ ...registration, profilePhoto: new File(["image"], "profile-photo.jpg", { type: "image/jpeg" }) }),
  },
  {
    endpoint: "/auth/register/confirm",
    execute: () =>
      accountRegistrationService.confirm(confirmation),
  },
  {
    endpoint: "/auth/register/resend",
    execute: () =>
      accountRegistrationService.resend({
        email: registration.email,
      }),
  },
];

describe("Registration API security", () => {
  let harness: ApiTestHarness;

  beforeEach(() => {
    resetSessionExpiration();
    harness = createApiTestHarness();
    clearWorkspace();
  });

  afterEach(() => {
    harness.restore();
    resetSessionExpiration();
  });

  it.each(operations)(
    "protects $endpoint with CSRF",
    async ({ endpoint, execute }) => {
      api.defaults.adapter = async (config) => {
        if (config.url === endpoint) {
          expect(
            config.headers.get("X-CSRF-TOKEN"),
          ).toBe("csrf-token-1");

          expect(
            config.headers.get("X-Workspace-Id"),
          ).toBeUndefined();
        }

        return harness.adapter(config);
      };

      await execute();

      expect(harness.requests).toContainEqual({
        method: "post",
        url: endpoint,
        csrf: "csrf-token-1",
      });
    },
  );

  it.each(operations)(
    "does not terminate the session after $endpoint",
    async ({ execute }) => {
      const listener = vi.fn();
      const unsubscribe = onSessionExpired(listener);

      try {
        await execute();

        expect(listener).not.toHaveBeenCalled();

        expect(
          harness.requests.some(
            (request) => request.url === "/auth/logout",
          ),
        ).toBe(false);
      } finally {
        unsubscribe();
      }
    },
  );

  describe.each(operations)(
    "$endpoint rejection handling",
    ({ endpoint, execute }) => {
      it.each([400, 401, 403, 409, 429, 500, 503])(
        "does not retry or terminate the session after HTTP %i",
        async (status) => {
          const listener = vi.fn();
          const unsubscribe = onSessionExpired(listener);

          let attempts = 0;

          api.defaults.adapter = async (config) => {
            if (config.url === endpoint) {
              attempts += 1;

              throw new AxiosError(
                "Rejected",
                "ERR_BAD_RESPONSE",
                config,
                undefined,
                {
                  data: {},
                  status,
                  statusText: "Rejected",
                  headers: {},
                  config,
                },
              );
            }

            return harness.adapter(config);
          };

          try {
            await expect(execute()).rejects.toMatchObject({
              response: { status },
            });

            expect(attempts).toBe(1);
            expect(listener).not.toHaveBeenCalled();
          } finally {
            unsubscribe();
          }
        },
      );
    },
  );
});
