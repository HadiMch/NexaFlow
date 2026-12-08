import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";

import MfaEnrollmentForm from "../MfaEnrollmentForm";

const enrollment = {
  key: "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567",
  enrollmentUri:
    "otpauth://totp/NexaFlow:test@example.com?secret=ABCDEFGHIJKLMNOPQRSTUVWXYZ234567&issuer=NexaFlow&algorithm=SHA1&digits=6&period=30",
  expiresAt: "2099-01-01T00:00:00.000Z",
};

describe("MFA enrollment form", () => {
  it("renders QR-first enrollment with a manual setup fallback", () => {
    const { container } = render(
      <MfaEnrollmentForm
        enrollment={enrollment}
        busy={false}
        onEnroll={vi.fn()}
        onConfirm={vi.fn()}
        onCancel={vi.fn()}
      />,
    );

    expect(
      screen.getByText(/scan this QR code/i),
    ).toBeInTheDocument();

    expect(container.querySelector("svg")).not.toBeNull();

    expect(
      screen.getByText(/enter the setup key manually/i),
    ).toBeInTheDocument();
  });

  it("reveals the manual setup key when requested", () => {
    render(
      <MfaEnrollmentForm
        enrollment={enrollment}
        busy={false}
        onEnroll={vi.fn()}
        onConfirm={vi.fn()}
        onCancel={vi.fn()}
      />,
    );

    fireEvent.click(
      screen.getByText(/enter the setup key manually/i),
    );

    expect(screen.getByText(enrollment.key)).toBeVisible();
  });

  it("confirms a valid six-digit authenticator code", async () => {
    const onConfirm = vi.fn().mockResolvedValue(undefined);

    render(
      <MfaEnrollmentForm
        enrollment={enrollment}
        busy={false}
        onEnroll={vi.fn()}
        onConfirm={onConfirm}
        onCancel={vi.fn()}
      />,
    );

    fireEvent.change(
      screen.getByLabelText(/authenticator code/i),
      { target: { value: "123456" } },
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: /enable two-factor authentication/i,
      }),
    );

    expect(onConfirm).toHaveBeenCalledWith("123456");
  });

  it("keeps the password requirement for starting enrollment", () => {
    const onEnroll = vi.fn().mockResolvedValue(undefined);

    render(
      <MfaEnrollmentForm
        enrollment={null}
        busy={false}
        onEnroll={onEnroll}
        onConfirm={vi.fn()}
        onCancel={vi.fn()}
      />,
    );

    expect(
      screen.getByLabelText(/current password/i),
    ).toBeInTheDocument();
  });
});
