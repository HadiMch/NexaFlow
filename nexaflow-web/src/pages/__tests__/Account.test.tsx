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

describe("Account Profile page", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountService.getProfile).mockResolvedValue(profile);
  });

  it("loads and displays the authenticated user's profile", async () => {
    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    expect(await screen.findByLabelText(/display name/i)).toHaveValue("Test User");

    expect(screen.queryByLabelText(/first name/i)).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/last name/i)).not.toBeInTheDocument();

    expect(screen.getByText("account@example.com")).toBeInTheDocument();

    expect(screen.getByText("Verified")).toBeInTheDocument();
  });

  it("keeps the email address read-only", async () => {
    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    expect(await screen.findByText(profile.email)).toBeInTheDocument();

    expect(
      screen.queryByRole("textbox", { name: /^email address$/i }),
    ).not.toBeInTheDocument();
  });

  it("disables saving when profile information is unchanged", async () => {
    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    await screen.findByLabelText(/display name/i);

    expect(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    ).toBeDisabled();
  });

  it("updates a trimmed display name without requiring first or last names", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.getProfile).mockResolvedValue({
      ...profile,
      firstName: null,
      lastName: null,
    });

    vi.mocked(accountService.updateProfile).mockResolvedValue({
      ...profile,
      firstName: null,
      lastName: null,
      displayName: "Updated Profile",
    });

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    const displayName = await screen.findByLabelText(/display name/i);

    await user.clear(displayName);
    await user.type(displayName, "  Updated Profile  ");

    await user.click(screen.getByRole("button", {
      name: /save changes/i,
    }));

    await waitFor(() => {
      expect(accountService.updateProfile).toHaveBeenCalledExactlyOnceWith({
        displayName: "Updated Profile",
      });
    });

    expect(await screen.findByText(
      "Your profile has been updated successfully.",
    )).toBeInTheDocument();

    expect(screen.getByLabelText(/display name/i))
      .toHaveValue("Updated Profile");
  });

  it("updates the display name without changing the sign-in email", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.updateProfile).mockResolvedValue({
      ...profile,
      displayName: "Hadi",
    });

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    const displayName = await screen.findByLabelText(/display name/i);

    await user.clear(displayName);
    await user.type(displayName, "Hadi");

    await user.click(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    );

    await waitFor(() => {
      expect(accountService.updateProfile).toHaveBeenCalledExactlyOnceWith({
        displayName: "Hadi",
      });
    });

    expect(
      await screen.findByText("Your profile has been updated successfully."),
    ).toBeInTheDocument();

    expect(screen.getByText("account@example.com")).toBeInTheDocument();
  });
  it("rejects an empty or whitespace-only display name", async () => {
    const user = userEvent.setup();

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    const displayName = await screen.findByLabelText(/display name/i);

    await user.clear(displayName);
    await user.type(displayName, "   ");

    expect(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    ).toBeDisabled();

    expect(accountService.updateProfile).not.toHaveBeenCalled();
  });

  it("resets unsaved profile changes", async () => {
    const user = userEvent.setup();

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    const displayName = await screen.findByLabelText(/display name/i);

    await user.clear(displayName);
    await user.type(displayName, "Unsaved");

    await user.click(
      screen.getByRole("button", {
        name: /^reset$/i,
      }),
    );

    expect(displayName).toHaveValue("Test User");

    expect(accountService.updateProfile).not.toHaveBeenCalled();
  });

  it("preserves entered values when saving fails", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.updateProfile).mockRejectedValueOnce(
      new Error("Request failed"),
    );

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    const displayName = await screen.findByLabelText(/display name/i);

    await user.clear(displayName);
    await user.type(displayName, "Unsaved");

    await user.click(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    );

    expect(await screen.findByText("Unable to update your profile. Please try again."),
    );

    expect(displayName).toHaveValue("Unsaved");

    expect(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    ).toBeEnabled();
  });
});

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
