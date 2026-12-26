import { within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import AccountMfaPanel from "../AccountMfaPanel";
import useAccountMfa from "../../../hooks/useAccountMfa";

vi.mock("../../../hooks/useAccountMfa", () => ({
  default: vi.fn(),
}));

const mockedHook = vi.mocked(useAccountMfa);

function createState(enabled = false, available = true) {
  return {
    status: {
      enabled,
      available,
      enrollmentPending: false,
      enabledAt: null,
      remainingRecoveryCodes: 8,
    },
    enrollment: null,
    loading: false,
    busy: false,
    error: "",
    enroll: vi.fn().mockResolvedValue(undefined),
    confirm: vi.fn().mockResolvedValue(undefined),
    disable: vi.fn().mockResolvedValue(undefined),
    regenerate: vi.fn().mockResolvedValue(undefined),
    cancel: vi.fn(),
  };
}

describe("Account MFA panel", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("offers authenticator setup when MFA is disabled", () => {
    mockedHook.mockReturnValue(createState());

    render(<AccountMfaPanel />);

    expect(
      screen.getByRole("button", {
        name: "Set up authenticator",
      }),
    ).toBeInTheDocument();
  });

  it("does not offer enrollment when the feature is unavailable", () => {
    mockedHook.mockReturnValue(createState(false, false));

    render(<AccountMfaPanel />);

    expect(
      screen.queryByRole("button", {
        name: "Set up authenticator",
      }),
    ).not.toBeInTheDocument();
  });

  it("displays the remaining recovery-code count", () => {
    mockedHook.mockReturnValue(createState(true));

    render(<AccountMfaPanel />);

    expect(
      screen.getByText("Unused recovery codes: 8"),
    ).toBeInTheDocument();
  });

  it("requires password entry before enrollment", async () => {
    mockedHook.mockReturnValue(createState());

    const user = userEvent.setup();

    render(<AccountMfaPanel />);

    await user.click(
      screen.getByRole("button", {
        name: "Set up authenticator",
      }),
    );

    expect(
      screen.getByLabelText(/Current password/),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Continue" }),
    ).toBeDisabled();
  });

  it("requires reauthentication before disabling MFA", async () => {
    mockedHook.mockReturnValue(createState(true));

    const user = userEvent.setup();

    render(<AccountMfaPanel />);

    await user.click(
      screen.getByRole("button", { name: "Disable MFA" }),
    );

    expect(
      screen.getByLabelText(/Current password/),
    ).toBeInTheDocument();

    expect(
      screen.getByLabelText(/Authenticator code/),
    ).toBeInTheDocument();

    expect(
      within(screen.getByRole("dialog")).getByRole("button", { name: "Disable MFA" }),
    ).toBeDisabled();
  });
});
