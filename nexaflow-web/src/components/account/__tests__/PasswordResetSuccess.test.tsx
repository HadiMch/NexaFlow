import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import PasswordResetSuccess from "../PasswordResetSuccess";

describe("Password reset success navigation", () => {
  it("provides sign-in navigation for anonymous users", () => {
    render(
      <MemoryRouter>
        <PasswordResetSuccess
          status="anonymous"
          onRetrySession={vi.fn()}
        />
      </MemoryRouter>,
    );

    expect(screen.getByRole("link", { name: "Sign in" }))
      .toHaveAttribute("href", "/login");
  });

  it("provides dashboard navigation for a valid existing session", () => {
    render(
      <MemoryRouter>
        <PasswordResetSuccess
          status="authenticated"
          onRetrySession={vi.fn()}
        />
      </MemoryRouter>,
    );

    expect(
      screen.getByRole("link", { name: "Continue to dashboard" }),
    ).toHaveAttribute("href", "/");

    expect(screen.queryByRole("link", { name: "Sign in" }))
      .not.toBeInTheDocument();
  });

  it("does not navigate while session verification is pending", () => {
    render(
      <MemoryRouter>
        <PasswordResetSuccess
          status="loading"
          onRetrySession={vi.fn()}
        />
      </MemoryRouter>,
    );

    expect(screen.getByText("Verifying your current session..."))
      .toBeInTheDocument();

    expect(screen.queryByRole("link"))
      .not.toBeInTheDocument();
  });

  it("allows retry after inconclusive session verification", async () => {
    const onRetrySession = vi.fn();

    render(
      <MemoryRouter>
        <PasswordResetSuccess
          status="error"
          onRetrySession={onRetrySession}
        />
      </MemoryRouter>,
    );

    await userEvent.click(
      screen.getByRole("button", {
        name: "Retry session verification",
      }),
    );

    expect(onRetrySession).toHaveBeenCalledOnce();
    expect(screen.queryByRole("link")).not.toBeInTheDocument();

    expect(screen.getByText("Password reset successfully"))
      .toBeInTheDocument();
  });
});
