import { describe, expect, it } from "vitest";
import { render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router";

import RegistrationAccepted from
  "../../components/account/registration/RegistrationAccepted";

function renderPage() {
  return render(
    <MemoryRouter>
      <RegistrationAccepted />
    </MemoryRouter>,
  );
}

describe("Registration acceptance scenarios", () => {
  it("always presents both account scenarios", () => {
    renderPage();

    expect(
      screen.getByRole("region", {
        name: "New to NexaFlow?",
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("region", {
        name: "Already have an account?",
      }),
    ).toBeInTheDocument();
  });

  it("provides verification instructions and resend navigation", () => {
    renderPage();

    const scenario = screen.getByRole("region", {
      name: "New to NexaFlow?",
    });

    expect(scenario).toHaveTextContent("registration password");

    expect(
      within(scenario).getByRole("link", {
        name: "Request another verification email",
      }),
    ).toHaveAttribute("href", "/register/resend");
  });

  it("provides password recovery for existing accounts", () => {
    renderPage();

    const scenario = screen.getByRole("region", {
      name: "Already have an account?",
    });

    expect(scenario).toHaveTextContent(
      "No additional verification is needed.",
    );

    expect(
      within(scenario).getByRole("link", {
        name: "Forgot your password?",
      }),
    ).toHaveAttribute("href", "/forgot-password");
  });

  it("provides exactly one sign-in action", () => {
    renderPage();

    expect(
      screen.getAllByRole("link", {
        name: "Back to sign in",
      }),
    ).toHaveLength(1);

    expect(
      screen.getByRole("link", {
        name: "Back to sign in",
      }),
    ).toHaveAttribute("href", "/login");
  });

  it("preserves neutral acceptance messaging", () => {
    renderPage();

    expect(screen.getByRole("status")).toHaveTextContent(
      "Your next step depends on your account status.",
    );

    expect(
      screen.getByText("Remember to check your spam folder."),
    ).toBeInTheDocument();
  });
});