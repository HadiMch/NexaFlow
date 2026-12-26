import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import Register from "../Register";
import useAccountRegistration from "../../hooks/useAccountRegistration";

const submit = vi.fn();

vi.mock("../../hooks/useAccountRegistration", () => ({
  default: vi.fn(),
}));

function renderPage() {
  return render(
    <MemoryRouter>
      <Register />
    </MemoryRouter>,
  );
}

describe("Register page", () => {
  beforeEach(() => {
    vi.clearAllMocks();

    vi.mocked(useAccountRegistration).mockReturnValue({
      submitting: false,
      completed: false,
      error: "",
      submit,
      reset: vi.fn(),
    });
  });

  it("renders the account registration form", () => {
    renderPage();

    expect(
      screen.getByRole("heading", {
        name: "Create your account",
      }),
    ).toBeInTheDocument();

    expect(screen.getByLabelText(/^Email address/)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Workspace name/)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Password\s*\*?$/)).toBeInTheDocument();
    expect(screen.getByLabelText(/^Confirm password\s*\*?$/)).toBeInTheDocument();
  });

  it("disables submission when required fields are incomplete", () => {
    renderPage();

    expect(
      screen.getByRole("button", { name: "Create account" }),
    ).toBeDisabled();
  });

  it("submits valid registration details", async () => {
    const user = userEvent.setup();

    submit.mockResolvedValue(true);

    renderPage();

    await user.type(
      screen.getByLabelText(/^Display name/),
      "Example User",
    );

    await user.type(
      screen.getByLabelText(/^Email address/),
      "person@example.com",
    );

    await user.type(
      screen.getByLabelText(/^Workspace name/),
      "My Workspace",
    );

    await user.type(
      screen.getByLabelText(/^Password\s*\*?$/),
      "StrongPassword123!",
    );

    await user.type(
      screen.getByLabelText(/^Confirm password\s*\*?$/),
      "StrongPassword123!",
    );

    await user.click(
      screen.getByRole("button", { name: "Create account" }),
    );

    expect(submit).toHaveBeenCalledExactlyOnceWith({
      displayName: "Example User",
      profilePhoto: null,
      email: "person@example.com",
      workspaceName: "My Workspace",
      password: "StrongPassword123!",
      confirmPassword: "StrongPassword123!",
    });
  });

  it("does not submit mismatched passwords", async () => {
    const user = userEvent.setup();

    renderPage();

    await user.type(
      screen.getByLabelText(/^Display name/),
      "Example User",
    );

    await user.type(
      screen.getByLabelText(/^Email address/),
      "person@example.com",
    );

    await user.type(
      screen.getByLabelText(/^Workspace name/),
      "My Workspace",
    );

    await user.type(
      screen.getByLabelText(/^Password\s*\*?$/),
      "StrongPassword123!",
    );

    await user.type(
      screen.getByLabelText(/^Confirm password\s*\*?$/),
      "DifferentPassword123!",
    );

    expect(
      screen.getByRole("button", { name: "Create account" }),
    ).toBeDisabled();

    expect(submit).not.toHaveBeenCalled();
  });

  it("shows the accepted state without automatically signing in", () => {
    vi.mocked(useAccountRegistration).mockReturnValue({
      submitting: false,
      completed: true,
      error: "",
      submit,
      reset: vi.fn(),
    });

    renderPage();

    expect(
      screen.getByRole("heading", { name: "Check your email" }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("link", { name: "Back to sign in" }),
    ).toHaveAttribute("href", "/login");
  });

  it("displays registration errors", () => {
    vi.mocked(useAccountRegistration).mockReturnValue({
      submitting: false,
      completed: false,
      error: "Unable to process registration.",
      submit,
      reset: vi.fn(),
    });

    renderPage();

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Unable to process registration.",
    );
  });
});
