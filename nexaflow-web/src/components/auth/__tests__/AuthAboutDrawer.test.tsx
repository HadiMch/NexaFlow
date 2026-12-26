import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import AuthAboutDrawer from "../AuthAboutDrawer";

describe("Authentication information drawer", () => {
  const prototype = HTMLDialogElement.prototype;

  const originalShowModal =
    Object.getOwnPropertyDescriptor(prototype, "showModal");

  const originalClose =
    Object.getOwnPropertyDescriptor(prototype, "close");

  beforeEach(() => {
    Object.defineProperty(prototype, "showModal", {
      configurable: true,
      writable: true,
      value: vi.fn(function (this: HTMLDialogElement) {
        this.setAttribute("open", "");
      }),
    });

    Object.defineProperty(prototype, "close", {
      configurable: true,
      writable: true,
      value: vi.fn(function (this: HTMLDialogElement) {
        this.removeAttribute("open");
        this.dispatchEvent(new Event("close"));
      }),
    });
  });

  afterEach(() => {
    if (originalShowModal) {
      Object.defineProperty(prototype, "showModal", originalShowModal);
    } else {
      Reflect.deleteProperty(prototype, "showModal");
    }

    if (originalClose) {
      Object.defineProperty(prototype, "close", originalClose);
    } else {
      Reflect.deleteProperty(prototype, "close");
    }

    vi.restoreAllMocks();
  });

  it("is closed by default", () => {
    render(<AuthAboutDrawer />);

    expect(screen.queryByRole("dialog"))
      .not.toBeInTheDocument();

    expect(screen.getByRole("button", {
      name: "What's NexaFlow?",
    })).toBeInTheDocument();
  });

  it("opens the product information on demand", async () => {
    render(<AuthAboutDrawer />);

    const user = userEvent.setup();

    await user.click(screen.getByRole("button", {
      name: "What's NexaFlow?",
    }));

    expect(screen.getByRole("dialog"))
      .toHaveAttribute("open");

    expect(screen.getByText("Business operations"))
      .toBeInTheDocument();

    expect(screen.getByText("Analytics and insights"))
      .toBeInTheDocument();

    expect(screen.getByText("Workspace collaboration"))
      .toBeInTheDocument();

    expect(screen.getByText("Account security"))
      .toBeInTheDocument();
  });

  it("closes the drawer using the close button", async () => {
    render(<AuthAboutDrawer />);

    const user = userEvent.setup();

    await user.click(screen.getByRole("button", {
      name: "What's NexaFlow?",
    }));

    await user.click(screen.getByRole("button", {
      name: "Close NexaFlow information",
    }));

    expect(screen.queryByRole("dialog"))
      .not.toBeInTheDocument();
  });

  it("restores focus to the opening button", async () => {
    render(<AuthAboutDrawer />);

    const user = userEvent.setup();

    const trigger = screen.getByRole("button", {
      name: "What's NexaFlow?",
    });

    await user.click(trigger);

    await user.click(screen.getByRole("button", {
      name: "Close NexaFlow information",
    }));

    expect(trigger).toHaveFocus();
  });

  it("closes when the dialog backdrop is clicked", async () => {
    render(<AuthAboutDrawer />);

    const user = userEvent.setup();

    await user.click(screen.getByRole("button", {
      name: "What's NexaFlow?",
    }));

    await user.click(screen.getByRole("dialog"));

    expect(screen.queryByRole("dialog"))
      .not.toBeInTheDocument();
  });

  it("remains open when its content is clicked", async () => {
    render(<AuthAboutDrawer />);

    const user = userEvent.setup();

    await user.click(screen.getByRole("button", {
      name: "What's NexaFlow?",
    }));

    await user.click(screen.getByText("Business operations"));

    expect(screen.getByRole("dialog"))
      .toHaveAttribute("open");
  });
});
