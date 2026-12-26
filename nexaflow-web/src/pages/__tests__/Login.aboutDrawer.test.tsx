import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import { useAuth } from "../../context/AuthContext";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

describe("Login information drawer integration", () => {
  const login = vi.fn();
  const prototype = HTMLDialogElement.prototype;

  const originalShowModal =
    Object.getOwnPropertyDescriptor(prototype, "showModal");

  const originalClose =
    Object.getOwnPropertyDescriptor(prototype, "close");

  beforeEach(() => {
    vi.resetAllMocks();

    login.mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue({
      user: null,
      status: "anonymous",
      login,
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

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

  function renderLogin() {
    render(
      <MemoryRouter>
        <Login />
      </MemoryRouter>,
    );
  }

  it("preserves entered credentials when opening and closing the drawer", async () => {
    renderLogin();

    const user = userEvent.setup();
    const email = screen.getByLabelText("Email address");
    const password = screen.getByLabelText("Password");

    await user.type(email, "test@example.com");
    await user.type(password, "ValidPassword!2026");

    await user.click(screen.getByRole("button", {
      name: "What's NexaFlow?",
    }));

    await user.click(screen.getByRole("button", {
      name: "Close NexaFlow information",
    }));

    expect(email).toHaveValue("test@example.com");
    expect(password).toHaveValue("ValidPassword!2026");
    expect(password).toHaveAttribute("type", "password");
    expect(login).not.toHaveBeenCalled();
  });

  it("does not initiate authentication when opening the drawer", async () => {
    renderLogin();

    const user = userEvent.setup();

    await user.click(screen.getByRole("button", {
      name: "What's NexaFlow?",
    }));

    expect(login).not.toHaveBeenCalled();
    expect(screen.getByRole("dialog")).toHaveAttribute("open");
  });

  it("preserves authentication after dismissing the drawer", async () => {
    renderLogin();

    const user = userEvent.setup();

    await user.type(
      screen.getByLabelText("Email address"),
      "test@example.com",
    );

    await user.type(
      screen.getByLabelText("Password"),
      "ValidPassword!2026",
    );

    await user.click(screen.getByRole("button", {
      name: "What's NexaFlow?",
    }));

    await user.click(screen.getByRole("button", {
      name: "Close NexaFlow information",
    }));

    await user.click(screen.getByRole("button", {
      name: "Sign in",
    }));

    expect(login).toHaveBeenCalledExactlyOnceWith({
      email: "test@example.com",
      password: "ValidPassword!2026",
    });
  });
});
