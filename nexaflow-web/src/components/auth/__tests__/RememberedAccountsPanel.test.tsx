import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import RememberedAccountsPanel from "../RememberedAccountsPanel";

const accounts = [
  {
    sessionId: "1234567890abcdef1234567890abcdef",
    email: "first@example.com",
    expiresAt: "2030-01-01T00:00:00Z",
  },
  {
    sessionId: "abcdef1234567890abcdef1234567890",
    email: "second@example.com",
    expiresAt: "2030-01-01T00:00:00Z",
  },
];

describe("RememberedAccountsPanel", () => {
  it("renders available remembered accounts", () => {
    render(
      <RememberedAccountsPanel
        accounts={accounts}
        onSelect={vi.fn()}
      />,
    );

    expect(screen.getAllByRole("button")).toHaveLength(2);
  });

  it("does not automatically select an account", () => {
    const onSelect = vi.fn();

    render(
      <RememberedAccountsPanel
        accounts={accounts}
        onSelect={onSelect}
      />,
    );

    expect(onSelect).not.toHaveBeenCalled();
  });

  it("selects only the explicitly chosen account", async () => {
    const onSelect = vi.fn();

    render(
      <RememberedAccountsPanel
        accounts={accounts}
        onSelect={onSelect}
      />,
    );

    await userEvent.click(
      screen.getByRole("button", { name: "second@example.com" }),
    );

    expect(onSelect).toHaveBeenCalledExactlyOnceWith(
      accounts[1].sessionId,
    );
  });

  it("disables account selection during authentication", () => {
    render(
      <RememberedAccountsPanel
        accounts={accounts}
        disabled
        onSelect={vi.fn()}
      />,
    );

    for (const button of screen.getAllByRole("button")) {
      expect(button).toBeDisabled();
    }
  });

  it("renders nothing when there are no remembered accounts", () => {
    const { container } = render(
      <RememberedAccountsPanel
        accounts={[]}
        onSelect={vi.fn()}
      />,
    );

    expect(container).toBeEmptyDOMElement();
  });
});
