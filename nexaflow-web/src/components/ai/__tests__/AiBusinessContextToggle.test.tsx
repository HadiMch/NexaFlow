import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import AiBusinessContextToggle from "../AiBusinessContextToggle";

describe("AI workspace data selection", () => {
  it("requests explicit activation", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();

    render(
      <AiBusinessContextToggle
        enabled={false}
        onChange={onChange}
      />,
    );

    const button = screen.getByRole("button", {
      name: "Include current workspace data",
    });

    expect(button.getAttribute("aria-pressed")).toBe("false");

    await user.click(button);

    expect(onChange).toHaveBeenCalledExactlyOnceWith(true);
  });

  it("allows workspace data to be disabled", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();

    render(
      <AiBusinessContextToggle
        enabled
        onChange={onChange}
      />,
    );

    await user.click(screen.getByRole("button"));

    expect(onChange).toHaveBeenCalledExactlyOnceWith(false);
  });

  it("prevents permission changes during generation", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();

    render(
      <AiBusinessContextToggle
        enabled={false}
        disabled
        onChange={onChange}
      />,
    );

    await user.click(screen.getByRole("button"));

    expect(onChange).not.toHaveBeenCalled();
  });
});
