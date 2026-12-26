import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useTheme } from "../../../hooks/useTheme";
import ThemeSwitcher from "../ThemeSwitcher";

vi.mock("../../../hooks/useTheme", () => ({
  useTheme: vi.fn(),
}));

const setTheme = vi.fn();

describe("Topbar theme dropdown", () => {
  beforeEach(() => {
    vi.clearAllMocks();

    vi.mocked(useTheme).mockReturnValue({
      theme: "dark",
      resolvedTheme: "dark",
      setTheme,
    });
  });

  it("renders a single appearance control", () => {
    render(<ThemeSwitcher />);

    expect(screen.getAllByRole("button")).toHaveLength(1);

    expect(screen.getByRole("button", {
      name: "Appearance: Dark",
    })).toBeInTheDocument();
  });

  it("shows all three theme preferences", async () => {
    const user = userEvent.setup();

    render(<ThemeSwitcher />);

    await user.click(screen.getByRole("button", {
      name: "Appearance: Dark",
    }));

    expect(screen.getByRole("button", {
      name: "Light theme",
    })).toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "Dark theme",
    })).toHaveAttribute("aria-pressed", "true");

    expect(screen.getByRole("button", {
      name: "System theme",
    })).toBeInTheDocument();
  });

  it.each([
    ["Light", "light"],
    ["Dark", "dark"],
    ["System", "system"],
  ])("selects the %s theme", async (label, value) => {
    const user = userEvent.setup();

    render(<ThemeSwitcher />);

    const trigger = screen.getByRole("button", {
      name: "Appearance: Dark",
    });

    await user.click(trigger);

    await user.click(screen.getByRole("button", {
      name: `${label} theme`,
    }));

    expect(setTheme).toHaveBeenCalledWith(value);
    expect(trigger).toHaveAttribute("aria-expanded", "false");
    expect(trigger).toHaveFocus();
  });

  it("closes the dropdown with Escape", async () => {
    const user = userEvent.setup();

    render(<ThemeSwitcher />);

    const trigger = screen.getByRole("button", {
      name: "Appearance: Dark",
    });

    await user.click(trigger);
    await user.keyboard("{Escape}");

    expect(trigger).toHaveAttribute("aria-expanded", "false");
    expect(trigger).toHaveFocus();
  });
});
