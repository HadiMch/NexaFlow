import { AxiosError } from "axios";
import { cleanup, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import api, { clearCsrfToken } from "../../services/api";
import {
  ACCOUNT_SESSION_HEADER,
  clearAccountSession,
  getSelectedAccountSession,
  selectAccountSession,
} from "../../services/apiSecurity/accountSessionSelection";
import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";
import { clearWorkspace } from "../../services/workspaceSelection";
import { mockUser, renderProvider } from "./authTestUtils";

const FIRST = "1234567890abcdef1234567890abcdef";
const SECOND = "abcdef1234567890abcdef1234567890";

const accountA = {
  ...mockUser,
  sessionId: FIRST,
};

const accountB = {
  ...mockUser,
  id: "account-b",
  email: "account-b@example.com",
  sessionId: SECOND,
};

const originalAdapter = api.defaults.adapter;

describe("actual authentication lifecycle integration", () => {
  const sessions = new Map([
    [FIRST, accountA],
    [SECOND, accountB],
  ]);

  const requests: {
    url: string;
    session: string | undefined;
    csrf: string | undefined;
  }[] = [];

  beforeEach(() => {
    clearAccountSession();
    clearCsrfToken();
    clearWorkspace();
    resetSessionExpiration();

    sessions.clear();
    sessions.set(FIRST, accountA);
    sessions.set(SECOND, accountB);
    requests.length = 0;

    api.defaults.adapter = async (config) => {
      const url = config.url ?? "";
      const session = config.headers
        .get(ACCOUNT_SESSION_HEADER)?.toString();
      const csrf = config.headers
        .get("X-CSRF-TOKEN")?.toString();

      requests.push({ url, session, csrf });

      const selected = session
        ? sessions.get(session)
        : undefined;

      function unauthorized(): never {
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

      let data: unknown = {};

      if (url === "/auth/csrf") {
        data = {
          token: `csrf-${selected?.sessionId ?? "anonymous"}`,
        };
      }

      if (url === "/auth/me") {
        data = selected ?? unauthorized();
      }

      if (url === "/auth/login") {
        expect(csrf).toBe(
          `csrf-${selected?.sessionId ?? "anonymous"}`,
        );

        sessions.set(FIRST, accountA);
        data = accountA;
      }

      if (url === "/auth/logout") {
        if (!selected) unauthorized();

        expect(csrf).toBe(`csrf-${session}`);
        sessions.delete(session!);
      }

      return {
        data,
        status: url === "/auth/logout" ? 204 : 200,
        statusText: "OK",
        headers: {},
        config,
      };
    };
  });

  afterEach(() => {
    cleanup();
    api.defaults.adapter = originalAdapter;
    clearAccountSession();
    clearCsrfToken();
    clearWorkspace();
    resetSessionExpiration();
  });

  async function expectStatus(status: string) {
    await waitFor(() => {
      expect(screen.getByTestId("auth-status"))
        .toHaveTextContent(status);
    });
  }

  it("does not authenticate without a selected session", async () => {
    renderProvider();

    await expectStatus("anonymous");

    expect(getSelectedAccountSession()).toBeNull();
  });

  it("activates the server-issued session after login", async () => {
    renderProvider();

    await expectStatus("anonymous");

    await userEvent.click(
      screen.getByRole("button", { name: "Login" }),
    );

    await expectStatus("authenticated");

    expect(getSelectedAccountSession()).toBe(FIRST);
    expect(screen.getByTestId("auth-email"))
      .toHaveTextContent(accountA.email);
  });

  it.each([FIRST, SECOND])(
    "restores the selected account %s",
    async (sessionId) => {
      selectAccountSession(sessionId);

      renderProvider();

      await expectStatus("authenticated");

      expect(screen.getByTestId("auth-email"))
        .toHaveTextContent(sessions.get(sessionId)!.email);

      expect(requests[0].session).toBe(sessionId);
    },
  );

  it("clears a revoked session during restoration", async () => {
    selectAccountSession(FIRST);
    sessions.delete(FIRST);

    renderProvider();

    await expectStatus("anonymous");

    expect(getSelectedAccountSession()).toBeNull();
  });

  it("logs out only the selected session", async () => {
    selectAccountSession(FIRST);

    renderProvider();

    await expectStatus("authenticated");

    await userEvent.click(
      screen.getByRole("button", { name: "Logout" }),
    );

    await expectStatus("anonymous");

    expect(getSelectedAccountSession()).toBeNull();
    expect(sessions.has(FIRST)).toBe(false);
    expect(sessions.has(SECOND)).toBe(true);

    expect(requests.find(
      (request) => request.url === "/auth/logout",
    )).toMatchObject({
      session: FIRST,
      csrf: `csrf-${FIRST}`,
    });
  });

  it("preserves the selected account during refresh", async () => {
    selectAccountSession(SECOND);

    renderProvider();

    await expectStatus("authenticated");

    await userEvent.click(
      screen.getByRole("button", { name: "Refresh session" }),
    );

    await expectStatus("authenticated");

    expect(getSelectedAccountSession()).toBe(SECOND);
    expect(screen.getByTestId("auth-email"))
      .toHaveTextContent(accountB.email);
  });
});
