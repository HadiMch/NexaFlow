import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import ForgotPassword from "../ForgotPassword";
import { passwordRecoveryService } from "../../services/passwordRecoveryService";

vi.mock("../../services/passwordRecoveryService", () => ({
  passwordRecoveryService: {
    requestPasswordReset: vi.fn(),
  },
}));

function renderPage() {
  return render(
    <MemoryRouter>
      <ForgotPassword />
    </MemoryRouter>,
  );
}

describe("Forgot password page", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("disables submission until a valid email is entered", async () => {
    const user = userEvent.setup();

    renderPage();

    const submit = screen.getByRole("button", {
      name: "Send recovery instructions",
    });

    expect(submit).toBeDisabled();

    await user.type(
      screen.getByRole("textbox", { name: /email address/i }),
      "test@example.com",
    );

    expect(submit).toBeEnabled();
  });

  it("displays a generic success message without disclosing account existence", async () => {
    vi.mocked(
      passwordRecoveryService.requestPasswordReset,
    ).mockResolvedValue({
      message: "Internal account-specific response",
    });

    const user = userEvent.setup();

    renderPage();

    await user.type(
      screen.getByRole("textbox", { name: /email address/i }),
      "test@example.com",
    );

    await user.click(screen.getByRole("button", {
      name: "Send recovery instructions",
    }));

    expect(
      await screen.findByText("Check your email"),
    ).toBeInTheDocument();

    expect(screen.getByRole("status"))
      .toHaveTextContent("If an eligible account exists");

    expect(
      screen.queryByText("Internal account-specific response"),
    ).not.toBeInTheDocument();

    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
  });

  it("provides a return path to sign in", () => {
    renderPage();

    expect(
      screen.getByRole("link", { name: "Back to sign in" }),
    ).toHaveAttribute("href", "/login");
  });
});
