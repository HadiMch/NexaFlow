import { describe, expect, it } from "vitest";
import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import AccountDangerZone from "../AccountDangerZone";

describe("AccountDangerZone", () => {
  it("keeps sensitive fields hidden by default", () => {
    render(<AccountDangerZone />);

    expect(screen.getByRole("heading", {
      name: "Danger zone",
    })).toBeInTheDocument();

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    expect(screen.queryByLabelText(/confirm your password/i))
      .not.toBeInTheDocument();
  });

  it("opens the deactivation modal on demand", async () => {
    const user = userEvent.setup();

    render(<AccountDangerZone />);

    await user.click(screen.getByRole("button", {
      name: "Deactivate account",
    }));

    const dialog = screen.getByRole("dialog", {
      name: "Deactivate account",
    });

    expect(within(dialog).getByLabelText(/confirm your password/i))
      .toHaveAttribute("type", "password");

    expect(within(dialog).getByRole("button", {
      name: "Continue with password / MFA",
    })).toBeDisabled();
  });

  it("clears sensitive fields when dismissed", async () => {
    const user = userEvent.setup();

    render(<AccountDangerZone />);

    const trigger = screen.getByRole("button", {
      name: "Deactivate account",
    });

    await user.click(trigger);

    await user.type(
      screen.getByLabelText(/confirm your password/i),
      "ExamplePassword123!",
    );

    await user.click(screen.getByRole("button", {
      name: "Close dialog",
    }));

    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();

    await user.click(trigger);

    expect(screen.getByLabelText(/confirm your password/i))
      .toHaveValue("");
  });

  it("supports password visibility", async () => {
    const user = userEvent.setup();

    render(<AccountDangerZone />);

    await user.click(screen.getByRole("button", {
      name: "Deactivate account",
    }));

    const password = screen.getByLabelText(/confirm your password/i);

    await user.click(screen.getByRole("button", {
      name: "Show password",
    }));

    expect(password).toHaveAttribute("type", "text");

    await user.click(screen.getByRole("button", {
      name: "Hide password",
    }));

    expect(password).toHaveAttribute("type", "password");
  });
});
