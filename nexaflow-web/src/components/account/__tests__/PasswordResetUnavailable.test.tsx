import { describe, expect, it } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";

import PasswordResetUnavailable from "../PasswordResetUnavailable";

describe("Unavailable password reset verification", () => {
  it("provides safe guidance for missing verification credentials", () => {
    render(
      <MemoryRouter>
        <PasswordResetUnavailable />
      </MemoryRouter>,
    );

    expect(screen.getByText("Recovery link unavailable"))
      .toBeInTheDocument();

    expect(
      screen.getByRole("link", {
        name: "Request a new recovery link",
      }),
    ).toHaveAttribute("href", "/forgot-password");

    expect(screen.queryByLabelText(/password/i))
      .not.toBeInTheDocument();
  });
});
