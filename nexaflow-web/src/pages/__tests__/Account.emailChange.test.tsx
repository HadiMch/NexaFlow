import { beforeEach, describe, expect, it, vi } from "vitest";

import { render, screen } from "@testing-library/react";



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
  emailConfirmed: true,
  createdAt: "2026-11-20T10:00:00Z",
  lastLoginAt: "2026-11-25T12:00:00Z",
};

describe("Account email change integration", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountService.getProfile).mockResolvedValue(profile);
  });

  it("displays the email change section", async () => {
    render(<Account />);

    expect(await screen.findByRole("heading", {
      name: "Change email address",
    })).toBeInTheDocument();
  });

  it("displays the current authenticated email in the email change form", async () => {
    render(<Account />);

    const email = await screen.findByLabelText(
      /^Current email address$/i,
    );

    expect(email).toHaveValue(profile.email);
    expect(email).toHaveAttribute("readonly");
  });

  it("does not enable email change submission by default", async () => {
    render(<Account />);

    expect(await screen.findByRole("button", {
      name: "Send verification email",
    })).toBeDisabled();
  });

  it("keeps personal profile email editing disabled", async () => {
    render(<Account />);

    const email = await screen.findByLabelText(
      /^Email address$/i,
    );

    expect(email).toHaveAttribute("readonly");
  });

  it("keeps password management available alongside email management", async () => {
    render(<Account />);

    expect(await screen.findByRole("heading", {
      name: "Change password",
    })).toBeInTheDocument();

    expect(screen.getByRole("heading", {
      name: "Change email address",
    })).toBeInTheDocument();
  });
});

vi.mock("../../components/account/AccountSessionsPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountSecurityActivityPanel", () => ({
  default: () => null,
}));
