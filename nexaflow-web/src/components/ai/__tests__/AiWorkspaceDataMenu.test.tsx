import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import AiWorkspaceDataMenu from "../AiWorkspaceDataMenu";

describe("Compact workspace data menu", () => {
  it("is collapsed by default", () => {
    render(
      <AiWorkspaceDataMenu
        enabled={false}
        onChange={vi.fn()}
      />,
    );

    expect(
      screen.getByRole("button").getAttribute("aria-expanded"),
    ).toBe("false");

    expect(
      screen.queryByRole("region", {
        name: "Workspace data settings",
      }),
    ).toBeNull();
  });

  it("opens without granting data-sharing consent", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();

    render(
      <AiWorkspaceDataMenu
        enabled={false}
        onChange={onChange}
      />,
    );

    await user.click(screen.getByRole("button"));

    expect(
      screen.getByRole("region", {
        name: "Workspace data settings",
      }),
    ).toBeTruthy();

    expect(onChange).not.toHaveBeenCalled();
  });

  it("requires explicit activation and closes after selection", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();

    render(
      <AiWorkspaceDataMenu
        enabled={false}
        onChange={onChange}
      />,
    );

    await user.click(screen.getByRole("button"));

    await user.click(
      screen.getByRole("button", {
        name: "Include current workspace data",
      }),
    );

    expect(onChange).toHaveBeenCalledExactlyOnceWith(true);

    expect(
      screen.queryByRole("region", {
        name: "Workspace data settings",
      }),
    ).toBeNull();
  });

  it("closes with Escape without changing consent", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();

    render(
      <AiWorkspaceDataMenu
        enabled={false}
        onChange={onChange}
      />,
    );

    const trigger = screen.getByRole("button");

    await user.click(trigger);
    await user.keyboard("{Escape}");

    expect(trigger.getAttribute("aria-expanded")).toBe("false");
    expect(document.activeElement).toBe(trigger);
    expect(onChange).not.toHaveBeenCalled();
  });
});
