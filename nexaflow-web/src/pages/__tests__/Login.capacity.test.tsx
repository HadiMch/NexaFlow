import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router";

import { useAuth } from "../../context/AuthContext";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

const CAPACITY_MESSAGE =
  "The browser session limit has been reached. Sign out of an existing session before continuing.";

describe("Login session capacity handling", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  async function submitLogin(status: number, code?: string) {
    const login = vi.fn().mockRejectedValue({
      isAxiosError: true,
      response: {
        status,
        data: { code },
        headers: {},
      },
    });

    vi.mocked(useAuth).mockReturnValue({
      user: null,
      status: "anonymous",
      login,
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    render(
      <MemoryRouter initialEntries={["/login"]}>
        <Routes>
          <Route path="/login" element={<Login />} />
        </Routes>
      </MemoryRouter>,
    );

    const user = userEvent.setup();

    await user.type(
      screen.getByLabelText("Email address"),
      "test@example.com",
    );

    await user.type(
      screen.getByLabelText("Password"),
      "ValidPassword!2026",
    );

    await user.click(
      screen.getByRole("button", { name: "Sign in" }),
    );

    expect(login).toHaveBeenCalledOnce();

    return screen.findByRole("alert");
  }

  it("displays the capacity error after a matching conflict", async () => {
    const alert = await submitLogin(
      409,
      "session_capacity_reached",
    );

    expect(alert).toHaveTextContent(CAPACITY_MESSAGE);

    expect(
      screen.getByRole("button", { name: "Sign in" }),
    ).toBeEnabled();
  });

  it("does not treat capacity exhaustion as account lockout", async () => {
    await submitLogin(409, "session_capacity_reached");

    expect(screen.getByLabelText("Email address")).toBeEnabled();
    expect(screen.getByLabelText("Password")).toBeEnabled();
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });

  it.each([undefined, "unexpected_conflict"])(
    "does not misclassify an unrelated conflict: %s",
    async (code) => {
      const alert = await submitLogin(409, code);

      expect(alert).not.toHaveTextContent(CAPACITY_MESSAGE);
      expect(alert).toHaveTextContent(
        "Authentication is temporarily unavailable.",
      );
    },
  );

  it("preserves invalid credential error handling", async () => {
    const alert = await submitLogin(401);

    expect(alert).toHaveTextContent("Invalid email or password.");
  });

  it("does not accept a capacity code with an unrelated status", async () => {
    const alert = await submitLogin(
      500,
      "session_capacity_reached",
    );

    expect(alert).not.toHaveTextContent(CAPACITY_MESSAGE);
  });
});
