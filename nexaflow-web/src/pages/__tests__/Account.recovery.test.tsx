import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { render, screen, waitFor } from "@testing-library/react";

import userEvent from "@testing-library/user-event";

import Account from "../Account";
import { accountService } from "../../services/accountService";
import type { AccountProfile } from "../../types/account";

vi.mock("../../services/accountService", () => ({
  accountService: {
    getProfile: vi.fn(),
    updateProfile: vi.fn(),
  },
}));

vi.mock("../../context/AuthContext", () => ({
  useAuth: () => ({
    status: "authenticated",
    user: {
      sessionId: "1234567890abcdef1234567890abcdef", id: "account-user",
      email: "account@example.com",
      workspaces: [],
    },
  }),
}));

const profile: AccountProfile = {
  id: "account-user",
  email: "account@example.com",
  firstName: "Test",
  lastName: "User",
  displayName: "Test User",
  emailConfirmed: true,
  createdAt: "2026-11-20T10:00:00Z",
  lastLoginAt: "2026-11-25T12:00:00Z",
};

describe("Account profile recovery and isolation", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountService.getProfile).mockResolvedValue(profile);
  });

  it("allows retrying after a profile loading failure", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.getProfile).mockRejectedValueOnce(
      new Error("Network error"),
    );

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to load your account profile.",
    );

    await user.click(
      screen.getByRole("button", {
        name: /refresh/i,
      }),
    );

    expect(await screen.findByLabelText(/display name/i)).toHaveValue("Test User");

    expect(accountService.getProfile).toHaveBeenCalledTimes(2);
  });

  it("never displays another user's profile", async () => {
    vi.mocked(accountService.getProfile).mockResolvedValueOnce({
      ...profile,
      id: "another-user",
      email: "private@example.com",
      displayName: "Private",
    });

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    expect(
      await screen.findByText("Your account profile is unavailable."),
    ).toBeInTheDocument();

    expect(
      screen.queryByText("private@example.com"),
    ).not.toBeInTheDocument();

    expect(screen.queryByLabelText(/display name/i)).not.toBeInTheDocument();
  });

  it("allows completing an existing profile with a missing display name", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.getProfile).mockResolvedValueOnce({
      ...profile,
      firstName: null,
      lastName: null,
      displayName: null,
    });

    vi.mocked(accountService.updateProfile).mockResolvedValueOnce(profile);

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    const displayName = await screen.findByLabelText(/display name/i);

    expect(displayName).toHaveValue("");

    await user.type(displayName, "Test User");

    await user.click(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    );

    await waitFor(() => {
      expect(accountService.updateProfile).toHaveBeenCalledExactlyOnceWith({
        displayName: "Test User",
      });
    });

    expect(
      await screen.findByText("Your profile has been updated successfully."),
    ).toBeInTheDocument();
  });
});

vi.mock("../../components/account/AccountSessionsPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountSecurityActivityPanel", () => ({
  default: () => null,
}));
