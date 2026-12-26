import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import PasswordResetForm from "../PasswordResetForm";
import { passwordRecoveryService } from "../../../services/passwordRecoveryService";

vi.mock("../../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    confirmPasswordReset: vi.fn(),
  },
}));

const verification = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "SyntheticVerification",
};

function renderForm() {
  const onCompleted = vi.fn();
  const onCancel = vi.fn();

  render(
    <PasswordResetForm
      verification={verification}
      onCompleted={onCompleted}
      onCancel={onCancel}
    />,
  );

  return { onCompleted, onCancel };
}

describe("Password reset form", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("does not require the current password", () => {
    renderForm();

    expect(
      screen.queryByLabelText(/current password/i),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByText("Different from your current password"),
    ).not.toBeInTheDocument();
  });

  it("uses secure password input attributes", () => {
    renderForm();

    for (const label of [
      /^new password/i,
      /^confirm new password/i,
    ]) {
      const input = screen.getByLabelText(label);

      expect(input).toHaveAttribute("type", "password");
      expect(input).toHaveAttribute("autocomplete", "new-password");
      expect(input).toHaveAttribute("maxlength", "256");
      expect(input).toHaveClass("nf-auth-field");
    }
  });

  it("reveals and conceals each password independently without submitting", async () => {
    const user = userEvent.setup();
    renderForm();

    const newPassword = screen.getByLabelText(/^new password/i);
    const confirmation = screen.getByLabelText(/^confirm new password/i);

    await user.type(newPassword, "SecureRecoveryPassword!2026");
    await user.type(confirmation, "SecureRecoveryPassword!2026");

    await user.click(
      screen.getByRole("button", { name: "Show new password" }),
    );

    expect(newPassword).toHaveAttribute("type", "text");
    expect(confirmation).toHaveAttribute("type", "password");

    await user.click(
      screen.getByRole("button", { name: "Show confirmation password" }),
    );

    expect(newPassword).toHaveAttribute("type", "text");
    expect(confirmation).toHaveAttribute("type", "text");

    await user.click(
      screen.getByRole("button", { name: "Hide new password" }),
    );

    expect(newPassword).toHaveAttribute("type", "password");
    expect(confirmation).toHaveAttribute("type", "text");

    await user.click(
      screen.getByRole("button", { name: "Hide confirmation password" }),
    );

    expect(newPassword).toHaveAttribute("type", "password");
    expect(confirmation).toHaveAttribute("type", "password");

    expect(newPassword).toHaveValue("SecureRecoveryPassword!2026");
    expect(confirmation).toHaveValue("SecureRecoveryPassword!2026");

    expect(
      passwordRecoveryService.confirmPasswordReset,
    ).not.toHaveBeenCalled();
  });

  it("prevents confirmation while passwords differ", async () => {
    const user = userEvent.setup();

    renderForm();

    await user.type(
      screen.getByLabelText(/^new password/i),
      "SecureRecoveryPassword!2026",
    );

    await user.type(
      screen.getByLabelText(/^confirm new password/i),
      "DifferentPassword!2026",
    );

    expect(
      screen.getByRole("button", { name: "Reset password" }),
    ).toBeDisabled();

    expect(
      screen.getByText("Passwords do not match."),
    ).toBeInTheDocument();
  });

  it("submits valid matching passwords", async () => {
    vi.mocked(
      passwordRecoveryService.confirmPasswordReset,
    ).mockResolvedValue({
      message: "Success",
      requiresReauthentication: true,
    });

    const user = userEvent.setup();
    const { onCompleted } = renderForm();

    const password = "SecureRecoveryPassword!2026";

    await user.type(
      screen.getByLabelText(/^new password/i),
      password,
    );

    await user.type(
      screen.getByLabelText(/^confirm new password/i),
      password,
    );

    await user.click(
      screen.getByRole("button", { name: "Reset password" }),
    );

    expect(onCompleted).toHaveBeenCalledOnce();

    expect(
      screen.getByLabelText(/^new password/i),
    ).toHaveValue("");
  });

  it("allows recovery cancellation without submitting credentials", async () => {
    const user = userEvent.setup();
    const { onCancel } = renderForm();

    await user.click(screen.getByRole("button", { name: "Cancel" }));

    expect(onCancel).toHaveBeenCalledOnce();

    expect(
      passwordRecoveryService.confirmPasswordReset,
    ).not.toHaveBeenCalled();
  });
});
