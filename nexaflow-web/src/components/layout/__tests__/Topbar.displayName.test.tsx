import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAuth } from "../../../context/AuthContext";
import Topbar from "../Topbar";

vi.mock("../../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../ThemeSwitcher", () => ({
  default: () => null,
}));

vi.mock("../WorkspaceSelector", () => ({
  default: () => null,
}));

const logout = vi.fn();

function renderTopbar(displayName?: string | null) {
  vi.mocked(useAuth).mockReturnValue({
    user: {
      id: "account-1",
      sessionId: "abcdef1234567890abcdef1234567890",
      email: "hadi@example.com",
      displayName,
      workspaces: [],
    },
    logout,
  } as unknown as ReturnType<typeof useAuth>);

  return render(
    <MemoryRouter initialEntries={["/dashboard"]}>
      <Topbar onOpenMenu={vi.fn()} />
    </MemoryRouter>,
  );
}

describe("Topbar account identity", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    logout.mockResolvedValue(undefined);
  });

  it("shows the trimmed display name without exposing email in the header", () => {
    renderTopbar("  Hadi Mcheimech  ");

    expect(screen.getByText("Hadi Mcheimech"))
      .toBeInTheDocument();

    expect(screen.queryByText("hadi@example.com"))
      .not.toBeInTheDocument();
  });

  it("reveals the email inside the account dropdown", async () => {
    const user = userEvent.setup();

    renderTopbar("Hadi Mcheimech");

    await user.click(screen.getByRole("button", {
      name: "Account options for Hadi Mcheimech",
    }));

    expect(screen.getByText("hadi@example.com"))
      .toBeInTheDocument();

    expect(screen.getByRole("link", {
      name: "My account",
    })).toHaveAttribute("href", "/account");
  });

  it.each([undefined, null, "   "])(
    "uses a neutral label when display name is %s",
    async (displayName) => {
      const user = userEvent.setup();

      renderTopbar(displayName);

      expect(screen.getByText("Account"))
        .toBeInTheDocument();

      await user.click(screen.getByRole("button", {
        name: "Account options for Account",
      }));

      expect(screen.getByText("hadi@example.com"))
        .toBeInTheDocument();
    },
  );

  it("closes the account dropdown with Escape", async () => {
    const user = userEvent.setup();

    renderTopbar("Hadi");

    const trigger = screen.getByRole("button", {
      name: "Account options for Hadi",
    });

    await user.click(trigger);

    expect(trigger).toHaveAttribute("aria-expanded", "true");

    await user.keyboard("{Escape}");

    expect(trigger).toHaveAttribute("aria-expanded", "false");
    expect(trigger).toHaveFocus();
  });

  it("signs out through the account dropdown", async () => {
    const user = userEvent.setup();

    renderTopbar("Hadi");

    await user.click(screen.getByRole("button", {
      name: "Account options for Hadi",
    }));

    await user.click(screen.getByRole("button", {
      name: "Sign out",
    }));

    expect(logout).toHaveBeenCalledTimes(1);
  });

  it("shows an error when sign out fails", async () => {
    const user = userEvent.setup();

    logout.mockRejectedValue(new Error("Sign out failed"));

    renderTopbar("Hadi");

    await user.click(screen.getByRole("button", {
      name: "Account options for Hadi",
    }));

    await user.click(screen.getByRole("button", {
      name: "Sign out",
    }));

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to sign out");
  });
});
