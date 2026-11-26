import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import AccountEmailChangeForm from "../AccountEmailChangeForm";

import { accountEmailChangeService } from "../../../services/accountEmailChangeService";

vi.mock("../../../services/accountEmailChangeService", () => ({
  accountEmailChangeService: {
    requestEmailChange: vi.fn(),
  },
}));

const CURRENT_EMAIL = "current@example.com";
const NEW_EMAIL = "replacement@example.com";
const PASSWORD = "SyntheticPassword!2026";

function renderForm() {
  return render(
    <AccountEmailChangeForm currentEmail={CURRENT_EMAIL} />,
  );
}

function fillForm(email = NEW_EMAIL, password = PASSWORD) {
  fireEvent.change(screen.getByLabelText(/^New email address/i), {
    target: { value: email },
  });

  fireEvent.change(screen.getByLabelText(/^Current password/i), {
    target: { value: password },
  });
}

function submitButton() {
  return screen.getByRole("button", {
    name: "Send verification email",
  });
}

describe("AccountEmailChangeForm behavior", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("displays the current email as read-only", () => {
    renderForm();

    const email = screen.getByLabelText("Current email address");

    expect(email).toHaveValue(CURRENT_EMAIL);
    expect(email).toHaveAttribute("readonly");
  });

  it("disables submission when the fields are empty", () => {
    renderForm();

    expect(submitButton()).toBeDisabled();
  });

  it("rejects an unchanged email address", () => {
    renderForm();

    fillForm("CURRENT@EXAMPLE.COM");

    expect(submitButton()).toBeDisabled();

    expect(screen.getByText(
      "The new email must differ from your current email.",
    )).toBeInTheDocument();
  });

  it("enables submission for valid input", () => {
    renderForm();

    fillForm();

    expect(submitButton()).toBeEnabled();
  });

  it("submits the request and displays verification instructions", async () => {
    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockResolvedValue({
      message: "Verification email sent.",
      expiresAt: "2026-11-26T19:00:00Z",
    });

    renderForm();

    fillForm();

    fireEvent.click(submitButton());

    await waitFor(() => {
      expect(screen.getByText(
        "Verification email sent.",
      )).toBeInTheDocument();
    });

    expect(
      accountEmailChangeService.requestEmailChange,
    ).toHaveBeenCalledWith(
      {
        newEmail: NEW_EMAIL,
        currentPassword: PASSWORD,
      },
      expect.any(AbortSignal),
    );

    expect(screen.getByLabelText(/^Current password/i)).toHaveValue("");
    expect(screen.getByLabelText(/^New email address/i)).toHaveValue("");

    expect(screen.getByText(/Check your inbox at/))
      .toHaveTextContent(NEW_EMAIL);
  });

  it("resets the form without sending a request", () => {
    renderForm();

    fillForm();

    fireEvent.click(screen.getByRole("button", {
      name: "Reset email change",
    }));

    expect(screen.getByLabelText(/^New email address/i)).toHaveValue("");
    expect(screen.getByLabelText(/^Current password/i)).toHaveValue("");

    expect(
      accountEmailChangeService.requestEmailChange,
    ).not.toHaveBeenCalled();
  });
});
