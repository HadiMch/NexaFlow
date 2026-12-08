import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import MfaLoginForm from "../MfaLoginForm";

function setup(options: {
  disabled?: boolean;
  remainingSeconds?: number;
} = {}) {
  const onVerify = vi.fn().mockResolvedValue(undefined);
  const onCancel = vi.fn();

  render(
    <MfaLoginForm
      submitting={false}
      disabled={options.disabled ?? false}
      remainingSeconds={options.remainingSeconds ?? 0}
      error=""
      onVerify={onVerify}
      onCancel={onCancel}
    />,
  );

  return {
    user: userEvent.setup(),
    onVerify,
    onCancel,
  };
}

describe("MFA login form", () => {
  it("submits a six-digit authenticator code", async () => {
    const { user, onVerify } = setup();

    await user.type(
      screen.getByLabelText("Authenticator code"),
      "012345",
    );

    await user.click(
      screen.getByRole("button", {
        name: "Verify and sign in",
      }),
    );

    expect(onVerify).toHaveBeenCalledWith("012345", false);
  });

  it("rejects invalid authenticator codes", async () => {
    const { user, onVerify } = setup();

    await user.type(
      screen.getByLabelText("Authenticator code"),
      "12345",
    );

    await user.click(
      screen.getByRole("button", {
        name: "Verify and sign in",
      }),
    );

    expect(onVerify).not.toHaveBeenCalled();

    expect(screen.getByRole("alert")).toHaveTextContent(
      "six-digit authenticator code",
    );
  });

  it("supports recovery-code verification", async () => {
    const { user, onVerify } = setup();

    await user.click(
      screen.getByRole("button", {
        name: "Use a recovery code",
      }),
    );

    await user.type(
      screen.getByLabelText("Recovery code"),
      "abcd-1234-abcd-1234-abcd-1234-abcd-1234",
    );

    await user.click(
      screen.getByRole("button", {
        name: "Verify and sign in",
      }),
    );

    expect(onVerify).toHaveBeenCalledWith(
      "ABCD1234ABCD1234ABCD1234ABCD1234",
      true,
    );
  });

  it("clears the code when changing verification method", async () => {
    const { user } = setup();

    await user.type(
      screen.getByLabelText("Authenticator code"),
      "123456",
    );

    await user.click(
      screen.getByRole("button", {
        name: "Use a recovery code",
      }),
    );

    expect(screen.getByLabelText("Recovery code"))
      .toHaveValue("");
  });

  it("supports returning to password login", async () => {
    const { user, onCancel } = setup();

    await user.click(
      screen.getByRole("button", {
        name: "Back to sign in",
      }),
    );

    expect(onCancel).toHaveBeenCalledOnce();
  });

  it("displays the remaining account lockout time", () => {
    setup({ disabled: true, remainingSeconds: 125 });

    expect(screen.getByRole("status"))
      .toHaveTextContent("Sign-in temporarily locked");

    expect(screen.getByRole("status"))
      .toHaveTextContent("02:05");
  });

  it("disables verification and method switching during lockout", async () => {
    const { onVerify } = setup({
      disabled: true,
      remainingSeconds: 60,
    });

    expect(screen.getByLabelText("Authenticator code"))
      .toBeDisabled();

    expect(screen.getByRole("button", {
      name: "Verify and sign in",
    })).toBeDisabled();

    expect(screen.getByRole("button", {
      name: "Use a recovery code",
    })).toBeDisabled();

    expect(onVerify).not.toHaveBeenCalled();
  });

  it("prevents cancellation during account lockout", async () => {
    const { user, onCancel } = setup({
      disabled: true,
      remainingSeconds: 30,
    });

    const cancelButton = screen.getByRole("button", {
      name: "Back to sign in",
    });

    expect(cancelButton).toBeDisabled();

    await user.click(cancelButton);

    expect(onCancel).not.toHaveBeenCalled();
  });});
