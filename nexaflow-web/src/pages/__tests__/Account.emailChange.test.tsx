import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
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

  it("displays the compact email management section", async () => {
    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    expect(await screen.findByRole("heading", {
      name: "Email address",
    })).toBeInTheDocument();

    expect(screen.getByText(profile.email)).toBeInTheDocument();
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });

  it("opens the email change modal on demand", async () => {
    const user = userEvent.setup();

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    await user.click(await screen.findByRole("button", {
      name: "Change email",
    }));

    expect(screen.getByRole("dialog", {
      name: "Change email address",
    })).toBeInTheDocument();

    const email = screen.getByLabelText(/^Current email address$/i);

    expect(email).toHaveValue(profile.email);
    expect(email).toHaveAttribute("readonly");
  });

  it("does not enable email change submission by default", async () => {
    const user = userEvent.setup();

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    await user.click(await screen.findByRole("button", {
      name: "Change email",
    }));

    expect(screen.getByRole("button", {
      name: "Send verification email",
    })).toBeDisabled();
  });

  it("removes the duplicated editable profile email field", async () => {
    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    await screen.findByText(profile.email);

    expect(screen.queryByRole("textbox", {
      name: /^email address$/i,
    })).not.toBeInTheDocument();
  });

  it("keeps email management separate from password management", async () => {
    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    expect(await screen.findByRole("heading", {
      name: "Email address",
    })).toBeInTheDocument();

    expect(screen.queryByRole("heading", {
      name: "Change password",
    })).not.toBeInTheDocument();
  });

  it("closes the email modal and clears its sensitive fields", async () => {
    const user = userEvent.setup();

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    const trigger = await screen.findByRole("button", {
      name: "Change email",
    });

    await user.click(trigger);
    await user.type(screen.getByLabelText(/current password/i), "TestPassword123!");

    await user.click(screen.getByRole("button", {
      name: "Close dialog",
    }));

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();

    await user.click(trigger);

    expect(screen.getByLabelText(/current password/i)).toHaveValue("");
  });

  it("supports password visibility without submitting the form", async () => {
    const user = userEvent.setup();

    render(<MemoryRouter initialEntries={["/account"]}><Account /></MemoryRouter>);

    await user.click(await screen.findByRole("button", {
      name: "Change email",
    }));

    const password = screen.getByLabelText(/current password/i);

    expect(password).toHaveAttribute("type", "password");

    await user.click(screen.getByRole("button", {
      name: "Show password",
    }));

    expect(password).toHaveAttribute("type", "text");

    await user.click(screen.getByRole("button", {
      name: "Hide password",
    }));

    expect(password).toHaveAttribute("type", "password");
  });
});

vi.mock("../../components/account/AccountSessionsPanel", () => ({
  default: () => null,
}));

vi.mock("../../components/account/AccountSecurityActivityPanel", () => ({
  default: () => null,
}));
