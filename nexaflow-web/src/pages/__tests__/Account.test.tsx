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
      id: "account-user",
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
    render(<Account />);

    expect(await screen.findByLabelText(/first name/i)).toHaveValue("Test");

    expect(screen.getByLabelText(/last name/i)).toHaveValue("User");

    expect(screen.getByLabelText(/email address/i)).toHaveValue(
      "account@example.com",
    );

    expect(screen.getByText("Verified")).toBeInTheDocument();
  });

  it("keeps the email address read-only", async () => {
    render(<Account />);

    const email = await screen.findByLabelText(/email address/i);

    expect(email).toHaveAttribute("readonly");
  });

  it("disables saving when profile information is unchanged", async () => {
    render(<Account />);

    await screen.findByLabelText(/first name/i);

    expect(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    ).toBeDisabled();
  });

  it("updates the profile with trimmed names", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.updateProfile).mockResolvedValue({
      ...profile,
      firstName: "Updated",
      lastName: "Profile",
    });

    render(<Account />);

    const firstName = await screen.findByLabelText(/first name/i);

    const lastName = screen.getByLabelText(/last name/i);

    await user.clear(firstName);
    await user.type(firstName, "  Updated  ");

    await user.clear(lastName);
    await user.type(lastName, "  Profile  ");

    await user.click(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    );

    await waitFor(() => {
      expect(accountService.updateProfile).toHaveBeenCalledExactlyOnceWith({
        firstName: "Updated",
        lastName: "Profile",
      });
    });

    expect(
      await screen.findByText("Your profile has been updated successfully."),
    ).toBeInTheDocument();

    expect(screen.getByLabelText(/first name/i)).toHaveValue("Updated");

    expect(screen.getByLabelText(/last name/i)).toHaveValue("Profile");
  });

  it("rejects empty or whitespace-only names", async () => {
    const user = userEvent.setup();

    render(<Account />);

    const firstName = await screen.findByLabelText(/first name/i);

    await user.clear(firstName);
    await user.type(firstName, "   ");

    expect(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    ).toBeDisabled();

    expect(accountService.updateProfile).not.toHaveBeenCalled();
  });

  it("resets unsaved profile changes", async () => {
    const user = userEvent.setup();

    render(<Account />);

    const firstName = await screen.findByLabelText(/first name/i);

    await user.clear(firstName);
    await user.type(firstName, "Unsaved");

    await user.click(
      screen.getByRole("button", {
        name: /^reset$/i,
      }),
    );

    expect(firstName).toHaveValue("Test");

    expect(accountService.updateProfile).not.toHaveBeenCalled();
  });

  it("preserves entered values when saving fails", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.updateProfile).mockRejectedValueOnce(
      new Error("Request failed"),
    );

    render(<Account />);

    const firstName = await screen.findByLabelText(/first name/i);

    await user.clear(firstName);
    await user.type(firstName, "Unsaved");

    await user.click(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    );

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to update your profile.",
    );

    expect(firstName).toHaveValue("Unsaved");

    expect(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    ).toBeEnabled();
  });

  it("allows retrying after a profile loading failure", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.getProfile).mockRejectedValueOnce(
      new Error("Network error"),
    );

    render(<Account />);

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to load your account profile.",
    );

    await user.click(
      screen.getByRole("button", {
        name: /refresh/i,
      }),
    );

    expect(await screen.findByLabelText(/first name/i)).toHaveValue("Test");

    expect(accountService.getProfile).toHaveBeenCalledTimes(2);
  });

  it("never displays another user's profile", async () => {
    vi.mocked(accountService.getProfile).mockResolvedValueOnce({
      ...profile,
      id: "another-user",
      email: "private@example.com",
      firstName: "Private",
    });

    render(<Account />);

    expect(
      await screen.findByText("Your account profile is unavailable."),
    ).toBeInTheDocument();

    expect(
      screen.queryByDisplayValue("private@example.com"),
    ).not.toBeInTheDocument();

    expect(screen.queryByLabelText(/first name/i)).not.toBeInTheDocument();
  });

  it("allows completing an existing profile with missing names", async () => {
    const user = userEvent.setup();

    vi.mocked(accountService.getProfile).mockResolvedValueOnce({
      ...profile,
      firstName: null,
      lastName: null,
    });

    vi.mocked(accountService.updateProfile).mockResolvedValueOnce(profile);

    render(<Account />);

    const firstName = await screen.findByLabelText(/first name/i);

    const lastName = screen.getByLabelText(/last name/i);

    expect(firstName).toHaveValue("");
    expect(lastName).toHaveValue("");

    await user.type(firstName, "Test");
    await user.type(lastName, "User");

    await user.click(
      screen.getByRole("button", {
        name: /save changes/i,
      }),
    );

    await waitFor(() => {
      expect(accountService.updateProfile).toHaveBeenCalledExactlyOnceWith({
        firstName: "Test",
        lastName: "User",
      });
    });

    expect(
      await screen.findByText("Your profile has been updated successfully."),
    ).toBeInTheDocument();
  });
});
