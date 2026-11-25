import { beforeEach, describe, expect, it, vi } from "vitest";

import { render, screen, waitFor } from "@testing-library/react";

import userEvent from "@testing-library/user-event";
import { AxiosError } from "axios";

import AccountPasswordForm from "../AccountPasswordForm";
import { accountService } from "../../../services/accountService";

vi.mock("../../../services/accountService", () => ({
  accountService: {
    changePassword: vi.fn(),
  },
}));

const CURRENT_PASSWORD = "CurrentPassword!2026";
const NEW_PASSWORD = "NewSecurePassword!2026";

async function fillForm(
  currentPassword = CURRENT_PASSWORD,
  newPassword = NEW_PASSWORD,
  confirmation = NEW_PASSWORD,
) {
  const user = userEvent.setup();

  await user.type(screen.getByLabelText(/^current password/i), currentPassword);

  await user.type(screen.getByLabelText(/^new password/i), newPassword);

  await user.type(
    screen.getByLabelText(/^confirm new password/i),
    confirmation,
  );

  return user;
}

function submitButton() {
  return screen.getByRole("button", {
    name: /^change password$/i,
  });
}

function createHttpError(status: number) {
  return new AxiosError(
    "Request rejected",
    "ERR_BAD_RESPONSE",
    undefined,
    undefined,
    {
      data: {},
      status,
      statusText: "Rejected",
      headers: {},
      config: { headers: {} } as never,
    },
  );
}

describe("AccountPasswordForm", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountService.changePassword).mockResolvedValue(undefined);
  });

  it("renders password inputs securely", () => {
    render(<AccountPasswordForm />);

    const current = screen.getByLabelText(/^current password/i);

    const next = screen.getByLabelText(/^new password/i);

    const confirmation = screen.getByLabelText(/^confirm new password/i);

    expect(current).toHaveAttribute("type", "password");
    expect(next).toHaveAttribute("type", "password");
    expect(confirmation).toHaveAttribute("type", "password");

    expect(current).toHaveAttribute("autocomplete", "current-password");

    expect(next).toHaveAttribute("autocomplete", "new-password");

    expect(confirmation).toHaveAttribute("autocomplete", "new-password");
  });

  it("disables submission when fields are empty", () => {
    render(<AccountPasswordForm />);

    expect(submitButton()).toBeDisabled();
  });

  it("rejects passwords shorter than 14 characters", async () => {
    render(<AccountPasswordForm />);

    await fillForm(CURRENT_PASSWORD, "Short123", "Short123");

    expect(submitButton()).toBeDisabled();

    expect(accountService.changePassword).not.toHaveBeenCalled();
  });

  it("rejects insufficient distinct characters", async () => {
    render(<AccountPasswordForm />);

    await fillForm(CURRENT_PASSWORD, "AAAAAAAAAAAAAA", "AAAAAAAAAAAAAA");

    expect(submitButton()).toBeDisabled();
  });

  it("rejects mismatched password confirmation", async () => {
    render(<AccountPasswordForm />);

    await fillForm(CURRENT_PASSWORD, NEW_PASSWORD, "DifferentPassword!2026");

    expect(submitButton()).toBeDisabled();

    expect(screen.getByText("Passwords do not match.")).toBeInTheDocument();
  });

  it("rejects reuse of the current password", async () => {
    render(<AccountPasswordForm />);

    await fillForm(CURRENT_PASSWORD, CURRENT_PASSWORD, CURRENT_PASSWORD);

    expect(submitButton()).toBeDisabled();
  });

  it("submits valid passwords without trimming", async () => {
    render(<AccountPasswordForm />);

    const current = ` ${CURRENT_PASSWORD} `;
    const next = ` ${NEW_PASSWORD} `;

    const user = await fillForm(current, next, next);

    await user.click(submitButton());

    await waitFor(() => {
      expect(accountService.changePassword).toHaveBeenCalledExactlyOnceWith({
        currentPassword: current,
        newPassword: next,
        confirmNewPassword: next,
      });
    });
  });

  it("clears password fields after success", async () => {
    render(<AccountPasswordForm />);

    const user = await fillForm();

    await user.click(submitButton());

    await waitFor(() => {
      expect(screen.getByLabelText(/^current password/i)).toHaveValue("");

      expect(screen.getByLabelText(/^new password/i)).toHaveValue("");

      expect(screen.getByLabelText(/^confirm new password/i)).toHaveValue("");
    });
  });

  it("resets all password fields without submitting", async () => {
    render(<AccountPasswordForm />);

    const user = await fillForm();

    await user.click(
      screen.getByRole("button", {
        name: /reset passwords/i,
      }),
    );

    expect(screen.getByLabelText(/^current password/i)).toHaveValue("");

    expect(screen.getByLabelText(/^new password/i)).toHaveValue("");

    expect(screen.getByLabelText(/^confirm new password/i)).toHaveValue("");

    expect(accountService.changePassword).not.toHaveBeenCalled();
  });

  it("prevents duplicate submissions while saving", async () => {
    let release!: () => void;

    const pending = new Promise<void>((resolve) => {
      release = resolve;
    });

    vi.mocked(accountService.changePassword).mockReturnValueOnce(pending);

    render(<AccountPasswordForm />);

    const user = await fillForm();

    await user.click(submitButton());

    expect(submitButton()).toBeDisabled();

    await user.click(submitButton());

    expect(accountService.changePassword).toHaveBeenCalledOnce();

    release();

    await waitFor(() => {
      expect(screen.getByLabelText(/^current password/i)).toHaveValue("");
    });
  });

  it("handles incorrect current passwords safely", async () => {
    vi.mocked(accountService.changePassword).mockRejectedValueOnce(
      createHttpError(400),
    );

    render(<AccountPasswordForm />);

    const user = await fillForm();

    await user.click(submitButton());

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Check your current password",
    );

    expect(screen.getByLabelText(/^current password/i)).toHaveValue("");

    expect(screen.getByLabelText(/^new password/i)).toHaveValue(NEW_PASSWORD);
  });

  it("handles rate limiting without automatic retries", async () => {
    vi.mocked(accountService.changePassword).mockRejectedValueOnce(
      createHttpError(429),
    );

    render(<AccountPasswordForm />);

    const user = await fillForm();

    await user.click(submitButton());

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Too many password change attempts",
    );

    expect(accountService.changePassword).toHaveBeenCalledOnce();
  });

  it("warns when the outcome of a password change is uncertain", async () => {
    vi.mocked(accountService.changePassword).mockRejectedValueOnce(
      new Error("Network error"),
    );

    render(<AccountPasswordForm />);

    const user = await fillForm();

    await user.click(submitButton());

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to confirm the password change",
    );

    expect(accountService.changePassword).toHaveBeenCalledOnce();
  });
});
