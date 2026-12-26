import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  cleanup,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import AuthProvider from "../../context/AuthProvider";
import Account from "../Account";
import Topbar from "../../components/layout/Topbar";

import { authService } from "../../services/authService";
import { accountService } from "../../services/accountService";

import {
  clearAccountSession,
  getSelectedAccountSession,
  selectAccountSession,
} from "../../services/apiSecurity/accountSessionSelection";

import { clearWorkspace } from "../../services/workspaceSelection";
import { resetSessionExpiration } from "../../services/apiSecurity/sessionEvents";

import type { AuthenticatedUser } from "../../services/authService";
import type { AccountProfile } from "../../types/account";

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
    completeMfa: vi.fn(),
  },
}));

vi.mock("../../services/accountService", () => ({
  accountService: {
    getProfile: vi.fn(),
    updateProfile: vi.fn(),
  },
}));

vi.mock("../../components/layout/ThemeSwitcher", () => ({
  default: () => null,
}));

vi.mock("../../components/layout/WorkspaceSelector", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountSessionsPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountSecurityActivityPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountMfaPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountConnectedAccountsPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountPasskeysPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountDeactivationPanel", () => ({
  default: () => null,
}));

const SESSION_ID = "1234567890abcdef1234567890abcdef";

const ORIGINAL_USER: AuthenticatedUser = {
  id: "account-user",
  sessionId: SESSION_ID,
  email: "account@example.com",
  displayName: "Original Name",
  workspaces: [],
};

const ORIGINAL_PROFILE: AccountProfile = {
  id: "account-user",
  email: "account@example.com",
  firstName: "Test",
  lastName: "User",
  displayName: "Original Name",
  emailConfirmed: true,
  createdAt: "2026-11-20T10:00:00Z",
  lastLoginAt: "2026-11-25T12:00:00Z",
};

let serverUser: AuthenticatedUser;
let serverProfile: AccountProfile;

describe("Display Name authenticated integration", () => {
  beforeEach(() => {
    vi.clearAllMocks();

    serverUser = { ...ORIGINAL_USER };
    serverProfile = { ...ORIGINAL_PROFILE };

    selectAccountSession(SESSION_ID);

    vi.mocked(authService.getCurrentUser).mockImplementation(
      async () => ({ ...serverUser }),
    );

    vi.mocked(accountService.getProfile).mockImplementation(
      async () => ({ ...serverProfile }),
    );

    vi.mocked(accountService.updateProfile).mockImplementation(
      async (request) => {
        serverProfile = {
          ...serverProfile,
          ...request,
        };

        serverUser = {
          ...serverUser,
          displayName: serverProfile.displayName ?? null,
        };

        return { ...serverProfile };
      },
    );
  });

  afterEach(() => {
    cleanup();
    clearAccountSession();
    clearWorkspace();
    resetSessionExpiration();
  });

  it("updates the Topbar immediately after saving the profile without changing the account session", async () => {
    const user = userEvent.setup();

    render(
      <MemoryRouter initialEntries={["/account"]}>
        <AuthProvider>
          <Topbar onOpenMenu={vi.fn()} />
          <Account />
        </AuthProvider>
      </MemoryRouter>,
    );



const accountMenu = await screen.findByRole("button", {
  name: "Account options for Original Name",
});
await user.click(accountMenu);
const signOut = await screen.findByRole("button", {
      name: "Sign out",
    });

    const topbar = signOut.closest("header");

    if (!topbar) {
      throw new Error("Authenticated Topbar was not rendered.");
    }

    await waitFor(() => {
      expect(
        within(topbar).getByRole("button", { name: "Account options for Original Name" }),
      ).toBeInTheDocument();
    });

    if (within(topbar).getByRole("button", { name: /^Account options for / }).getAttribute("aria-expanded") !== "true") {

      await user.click(within(topbar).getByRole("button", { name: /^Account options for / }));

    }
if (within(topbar).getByRole("button", { name: /^Account options for / }).getAttribute("aria-expanded") !== "true") {
  await user.click(within(topbar).getByRole("button", { name: /^Account options for / }));
}
expect(
      within(topbar).getByText("account@example.com"),
    ).toBeInTheDocument();

    const displayName = await screen.findByLabelText(/display name/i);

    await user.clear(displayName);
    await user.type(displayName, "Updated Display Name");

    await user.click(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    );

    await waitFor(() => {
      expect(accountService.updateProfile).toHaveBeenCalledExactlyOnceWith({
        displayName: "Updated Display Name",
      });
    });

    await waitFor(() => {
      expect(
        within(topbar).getByRole("button", { name: "Account options for Updated Display Name" }),
      ).toBeInTheDocument();
    });

    if (within(topbar).getByRole("button", { name: /^Account options for / }).getAttribute("aria-expanded") !== "true") {

      await user.click(within(topbar).getByRole("button", { name: /^Account options for / }));

    }
if (within(topbar).getByRole("button", { name: /^Account options for / }).getAttribute("aria-expanded") !== "true") {
  await user.click(within(topbar).getByRole("button", { name: /^Account options for / }));
}
expect(
      within(topbar).getByText("account@example.com"),
    ).toBeInTheDocument();

    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);

    expect(getSelectedAccountSession()).toBe(SESSION_ID);

    expect(serverUser.displayName).toBe("Updated Display Name");

    expect(
      await screen.findByText(
        "Your profile has been updated successfully.",
      ),
    ).toBeInTheDocument();
  });

  it.each([
    {
      label: "a different account ID",
      authenticatedUser: {
        ...ORIGINAL_USER,
        id: "different-account",
        displayName: "Wrong Account",
      },
    },
    {
      label: "a different session ID",
      authenticatedUser: {
        ...ORIGINAL_USER,
        sessionId: "abcdef1234567890abcdef1234567890",
        displayName: "Wrong Session",
      },
    },
  ])(
    "rejects a profile refresh that returns $label",
    async ({ authenticatedUser }) => {
      const user = userEvent.setup();

      vi.mocked(authService.getCurrentUser)
        .mockResolvedValueOnce({ ...ORIGINAL_USER })
        .mockResolvedValueOnce(authenticatedUser);

      render(
        <MemoryRouter initialEntries={["/account"]}>
          <AuthProvider>
            <Topbar onOpenMenu={vi.fn()} />
            <Account />
          </AuthProvider>
        </MemoryRouter>,
      );



const accountMenu = await screen.findByRole("button", {
  name: "Account options for Original Name",
});
await user.click(accountMenu);
const signOut = await screen.findByRole("button", {
        name: "Sign out",
      });

      const topbar = signOut.closest("header");

      if (!topbar) {
        throw new Error("Authenticated Topbar was not rendered.");
      }

      await waitFor(() => {
        expect(
          within(topbar).getByRole("button", { name: "Account options for Original Name" }),
        ).toBeInTheDocument();
      });

      const displayName = await screen.findByLabelText(/display name/i);

      await user.clear(displayName);
      await user.type(displayName, "Updated Display Name");

      await user.click(
        screen.getByRole("button", {
          name: /save changes/i,
        }),
      );

      await waitFor(() => {
        expect(accountService.updateProfile).toHaveBeenCalledTimes(1);
      });

      expect(
        await screen.findByText(
          "Your profile has been updated successfully.",
        ),
      ).toBeInTheDocument();

      expect(
        within(topbar).getByRole("button", { name: "Account options for Original Name" }),
      ).toBeInTheDocument();

      expect(
        within(topbar).queryByText("Wrong Account"),
      ).not.toBeInTheDocument();

      expect(
        within(topbar).queryByText("Wrong Session"),
      ).not.toBeInTheDocument();

      if (within(topbar).getByRole("button", { name: /^Account options for / }).getAttribute("aria-expanded") !== "true") {

        await user.click(within(topbar).getByRole("button", { name: /^Account options for / }));

      }
if (within(topbar).getByRole("button", { name: /^Account options for / }).getAttribute("aria-expanded") !== "true") {
  await user.click(within(topbar).getByRole("button", { name: /^Account options for / }));
}
expect(
        within(topbar).getByText("account@example.com"),
      ).toBeInTheDocument();

      expect(getSelectedAccountSession()).toBe(SESSION_ID);

      expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);

      expect(
        screen.getByRole("button", { name: "Sign out" }),
      ).toBeInTheDocument();
    },
  );
});
