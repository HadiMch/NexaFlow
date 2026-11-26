import {
  act,
  fireEvent,
  render,
  screen,
  waitFor,
} from "@testing-library/react";

import { AxiosError } from "axios";
import { beforeEach, describe, expect, it, vi } from "vitest";

import AccountEmailChangeForm from "../AccountEmailChangeForm";

import { accountEmailChangeService } from "../../../services/accountEmailChangeService";

import type {
  RequestEmailChangeResponse,
} from "../../../types/account";


vi.mock("../../../services/accountEmailChangeService", () => ({
  accountEmailChangeService: {
    requestEmailChange: vi.fn(),
  },
}));

function renderFilledForm() {
  const result = render(
    <AccountEmailChangeForm currentEmail="current@example.com" />,
  );

  fireEvent.change(screen.getByLabelText(/^New email address/i), {
    target: { value: "new@example.com" },
  });

  fireEvent.change(screen.getByLabelText(/^Current password/i), {
    target: { value: "SyntheticPassword!2026" },
  });

  return result;
}

describe("AccountEmailChangeForm security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("uses a password input with the correct autocomplete", () => {
    renderFilledForm();

    const password = screen.getByLabelText(/^Current password/i);

    expect(password).toHaveAttribute("type", "password");
    expect(password).toHaveAttribute("autocomplete", "current-password");
    expect(password).toHaveAttribute("maxlength", "256");
  });

  it("does not expose raw backend error details", async () => {
    const error = new AxiosError("Sensitive exception");

    Object.assign(error, {
      response: {
        status: 400,
        data: {
          message: "Sensitive backend information",
          token: "secret-token",
        },
      },
    });

    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockRejectedValue(error);

    renderFilledForm();

    fireEvent.click(screen.getByRole("button", {
      name: "Send verification email",
    }));

    await waitFor(() => {
      expect(screen.getByRole("alert")).toHaveTextContent(
        "Check your new email address and current password.",
      );
    });

    expect(screen.queryByText(/Sensitive/)).not.toBeInTheDocument();
    expect(screen.queryByText(/secret-token/)).not.toBeInTheDocument();

    expect(screen.getByLabelText(/^Current password/i)).toHaveValue("");
    expect(screen.getByLabelText(/^New email address/i))
      .toHaveValue("new@example.com");
  });

  it("disables fields and prevents duplicate submission while saving", async () => {
    let resolve!: (value: RequestEmailChangeResponse) => void;

    const pending = new Promise<RequestEmailChangeResponse>(
      (resolvePromise) => {
        resolve = resolvePromise;
      },
    );

    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockReturnValue(pending);

    renderFilledForm();

    const button = screen.getByRole("button", {
      name: "Send verification email",
    });

    fireEvent.click(button);

    expect(screen.getByLabelText(/^New email address/i)).toBeDisabled();
    expect(screen.getByLabelText(/^Current password/i)).toBeDisabled();
    expect(screen.getByRole("button", { name: "Reset email change" })).toBeDisabled();

    fireEvent.click(button);

    expect(
      accountEmailChangeService.requestEmailChange,
    ).toHaveBeenCalledTimes(1);

    await act(async () => {
      resolve({
        message: "Verification email sent.",
        expiresAt: "2026-11-26T19:00:00Z",
      });
    });

    expect(screen.getByLabelText(/^New email address/i)).toBeEnabled();
  });

  it("aborts an outstanding request when the form unmounts", async () => {
    let resolve!: (value: RequestEmailChangeResponse) => void;

    const pending = new Promise<RequestEmailChangeResponse>(
      (resolvePromise) => {
        resolve = resolvePromise;
      },
    );

    vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mockReturnValue(pending);

    const { unmount } = renderFilledForm();

    fireEvent.click(screen.getByRole("button", {
      name: "Send verification email",
    }));

    const signal = vi.mocked(
      accountEmailChangeService.requestEmailChange,
    ).mock.calls[0][1];

    unmount();

    expect(signal?.aborted).toBe(true);

    await act(async () => {
      resolve({
        message: "Verification email sent.",
        expiresAt: "2026-11-26T19:00:00Z",
      });
    });
  });
});
