import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import MfaRecoveryCodesDialog from "../MfaRecoveryCodesDialog";

const codes = Array.from(
  { length: 10 },
  (_, index) => index.toString(16).padStart(32, "A"),
);

describe("MFA recovery-code dialog", () => {
  const originalShowModal = Object.getOwnPropertyDescriptor(
    HTMLDialogElement.prototype, "showModal",
  );

  const originalClose = Object.getOwnPropertyDescriptor(
    HTMLDialogElement.prototype, "close",
  );

  beforeEach(() => {
    Object.defineProperty(
      HTMLDialogElement.prototype,
      "showModal",
      {
        configurable: true,
        writable: true,
        value: function (this: HTMLDialogElement) {
          this.setAttribute("open", "");
        },
      },
    );

    Object.defineProperty(
      HTMLDialogElement.prototype,
      "close",
      {
        configurable: true,
        writable: true,
        value: function (this: HTMLDialogElement) {
          this.removeAttribute("open");
        },
      },
    );
  });

  afterEach(() => {
    cleanup();

    if (originalShowModal) {
      Object.defineProperty(
        HTMLDialogElement.prototype,
        "showModal",
        originalShowModal,
      );
    } else {
      Reflect.deleteProperty(
        HTMLDialogElement.prototype, "showModal",
      );
    }

    if (originalClose) {
      Object.defineProperty(
        HTMLDialogElement.prototype,
        "close",
        originalClose,
      );
    } else {
      Reflect.deleteProperty(
        HTMLDialogElement.prototype, "close",
      );
    }
  });

  it("displays all ten recovery codes", () => {
    render(
      <MfaRecoveryCodesDialog
        codes={codes}
        onFinish={vi.fn()}
      />,
    );

    for (const code of codes) {
      expect(screen.getByText(code)).toBeInTheDocument();
    }
  });

  it("requires explicit acknowledgment", async () => {
    const user = userEvent.setup();
    const onFinish = vi.fn();

    render(
      <MfaRecoveryCodesDialog
        codes={codes}
        onFinish={onFinish}
      />,
    );

    const button = screen.getByRole("button", {
      name: "Continue to sign in",
    });

    expect(button).toBeDisabled();

    await user.click(screen.getByRole("checkbox"));

    expect(button).toBeEnabled();

    await user.click(button);

    expect(onFinish).toHaveBeenCalledOnce();
  });

  it("warns that downloaded codes are unencrypted", () => {
    render(
      <MfaRecoveryCodesDialog
        codes={codes}
        onFinish={vi.fn()}
      />,
    );

    expect(
      screen.getByText(/Downloads are unencrypted/),
    ).toBeInTheDocument();
  });
});
