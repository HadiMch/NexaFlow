import { describe, expect, it, vi, beforeEach } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import ConfirmRegistration from "../ConfirmRegistration";

import {
  getRegistrationVerification,
} from "../../services/accountRegistrationVerificationSession";

import useRegistrationConfirmation from "../../hooks/useRegistrationConfirmation";

vi.mock("../../services/accountRegistrationVerificationSession", () => ({
  getRegistrationVerification: vi.fn(),
}));

vi.mock("../../hooks/useRegistrationConfirmation", () => ({
  default: vi.fn(),
}));

const submit = vi.fn();

const validVerification = {
  requestId: "12345678-1234-1234-1234-123456789abc",
  token: "A".repeat(43),
};

function renderPage() {
  return render(
    <MemoryRouter>
      <ConfirmRegistration />
    </MemoryRouter>,
  );
}

describe("ConfirmRegistration page", () => {
  beforeEach(() => {
    vi.clearAllMocks();

    vi.mocked(getRegistrationVerification)
      .mockReturnValue(validVerification);

    vi.mocked(useRegistrationConfirmation).mockReturnValue({
      submitting: false,
      completed: false,
      error: "",
      submit,
    });
  });

  it("shows unavailable state when verification credentials are missing", () => {
    vi.mocked(getRegistrationVerification).mockReturnValue(null);

    renderPage();

    expect(
      screen.getByRole("heading", {
        name: "Verification link unavailable",
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("link", {
        name: "Request another verification email",
      }),
    ).toHaveAttribute("href", "/register/resend");

    expect(
      screen.queryByLabelText("Password"),
    ).not.toBeInTheDocument();
  });

  it("displays the confirmation form for valid verification credentials", () => {
    renderPage();

    expect(
      screen.getByRole("heading", {
        name: "Verify your NexaFlow account",
      }),
    ).toBeInTheDocument();

    expect(screen.getByLabelText(/^Password/)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Confirm password/)).toBeInTheDocument();
  });

  it("disables submission when passwords do not match", async () => {
    const user = userEvent.setup();

    renderPage();

    await user.type(
      screen.getByLabelText(/^Password/),
      "StrongPassword123!",
    );

    await user.type(
      screen.getByLabelText(/^Confirm password/),
      "DifferentPassword123!",
    );

    expect(
      screen.getByRole("button", { name: "Verify account" }),
    ).toBeDisabled();

    expect(submit).not.toHaveBeenCalled();
  });

  it("submits matching valid passwords", async () => {
    const user = userEvent.setup();

    submit.mockResolvedValue(true);

    renderPage();

    await user.type(
      screen.getByLabelText(/^Password/),
      "StrongPassword123!",
    );

    await user.type(
      screen.getByLabelText(/^Confirm password/),
      "StrongPassword123!",
    );

    await user.click(
      screen.getByRole("button", { name: "Verify account" }),
    );

    expect(submit).toHaveBeenCalledExactlyOnceWith(
      "StrongPassword123!",
    );
  });

  it("shows confirmation errors", () => {
    vi.mocked(useRegistrationConfirmation).mockReturnValue({
      submitting: false,
      completed: false,
      error: "The verification link or password is invalid or expired.",
      submit,
    });

    renderPage();

    expect(screen.getByRole("alert")).toHaveTextContent(
      "The verification link or password is invalid or expired.",
    );
  });

  it("shows the success state and sign-in link after confirmation", () => {
    vi.mocked(useRegistrationConfirmation).mockReturnValue({
      submitting: false,
      completed: true,
      error: "",
      submit,
    });

    renderPage();

    expect(
      screen.getByRole("heading", {
        name: "Account verified successfully",
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("link", { name: "Continue to sign in" }),
    ).toHaveAttribute("href", "/login");

    expect(submit).not.toHaveBeenCalled();
  });

  it("does not submit while confirmation is in progress", async () => {
    const user = userEvent.setup();

    vi.mocked(useRegistrationConfirmation).mockReturnValue({
      submitting: true,
      completed: false,
      error: "",
      submit,
    });

    renderPage();

    await user.type(
      screen.getByLabelText(/^Password/),
      "StrongPassword123!",
    );

    await user.type(
      screen.getByLabelText(/^Confirm password/),
      "StrongPassword123!",
    );

    expect(
      screen.getByRole("button", { name: "Verify account" }),
    ).toBeDisabled();

    expect(submit).not.toHaveBeenCalled();
  });
});
