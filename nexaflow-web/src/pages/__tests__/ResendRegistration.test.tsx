import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import ResendRegistration from "../ResendRegistration";
import useRegistrationResend from "../../hooks/useRegistrationResend";

const submit = vi.fn();

vi.mock("../../hooks/useRegistrationResend", () => ({
  default: vi.fn(),
}));

function renderPage() {
  return render(
    <MemoryRouter>
      <ResendRegistration />
    </MemoryRouter>,
  );
}

describe("ResendRegistration page", () => {
  beforeEach(() => {
    vi.clearAllMocks();

    vi.mocked(useRegistrationResend).mockReturnValue({
      submitting: false,
      completed: false,
      error: "",
      submit,
      reset: vi.fn(),
    });
  });

  it("renders the resend form", () => {
    renderPage();

    expect(
      screen.getByRole("heading", {
        name: "Resend verification email",
      }),
    ).toBeInTheDocument();

    expect(screen.getByLabelText(/^Email address/)).toBeInTheDocument();
  });

  it("disables submission for invalid email addresses", async () => {
    const user = userEvent.setup();

    renderPage();

    await user.type(
      screen.getByLabelText(/^Email address/),
      "invalid-email",
    );

    expect(
      screen.getByRole("button", {
        name: "Send verification email",
      }),
    ).toBeDisabled();

    expect(submit).not.toHaveBeenCalled();
  });

  it("submits a valid email address", async () => {
    const user = userEvent.setup();

    submit.mockResolvedValue(true);

    renderPage();

    await user.type(
      screen.getByLabelText(/^Email address/),
      "person@example.com",
    );

    await user.click(
      screen.getByRole("button", {
        name: "Send verification email",
      }),
    );

    expect(submit).toHaveBeenCalledExactlyOnceWith(
      "person@example.com",
    );
  });

  it("shows the generic accepted state after successful resend", () => {
    vi.mocked(useRegistrationResend).mockReturnValue({
      submitting: false,
      completed: true,
      error: "",
      submit,
      reset: vi.fn(),
    });

    renderPage();

    expect(screen.getByRole("status")).toHaveTextContent(
      "If the account is eligible, a verification email will be sent.",
    );

    expect(
      screen.queryByLabelText(/^Email address/),
    ).not.toBeInTheDocument();
  });

  it("displays safe error messages", () => {
    vi.mocked(useRegistrationResend).mockReturnValue({
      submitting: false,
      completed: false,
      error: "Unable to process the request. Please try again.",
      submit,
      reset: vi.fn(),
    });

    renderPage();

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Unable to process the request.",
    );
  });

  it("disables the form while submitting", () => {
    vi.mocked(useRegistrationResend).mockReturnValue({
      submitting: true,
      completed: false,
      error: "",
      submit,
      reset: vi.fn(),
    });

    renderPage();

    expect(
      screen.getByLabelText(/^Email address/),
    ).toBeDisabled();
  });
});
