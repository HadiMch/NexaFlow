import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";

import { useAuth } from "../../context/AuthContext";
import { rememberedSessionService } from "../../services/rememberedSessionService";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/rememberedSessionService", () => ({
  rememberedSessionService: {
    list: vi.fn(),
  },
}));

const account = {
  sessionId: "1234567890abcdef1234567890abcdef",
  email: "remembered@example.com",
  expiresAt: "2030-01-01T00:00:00Z",
};

describe("Login remembered account restoration", () => {
  const login = vi.fn();
  const restoreRememberedSession = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();

    login.mockResolvedValue(undefined);
    restoreRememberedSession.mockResolvedValue(undefined);

    vi.mocked(rememberedSessionService.list)
      .mockResolvedValue([account]);

    vi.mocked(useAuth).mockReturnValue({
      user: null,
      status: "anonymous",
      login,
      restoreRememberedSession,
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });
  });

  function renderLogin() {
    return render(
      <MemoryRouter>
        <Login />
      </MemoryRouter>,
    );
  }

  async function discover() {
    await userEvent.click(screen.getByRole("button", {
      name: "Use a remembered account",
    }));
  }

  it("does not automatically discover or restore accounts", () => {
    renderLogin();

    expect(rememberedSessionService.list).not.toHaveBeenCalled();
    expect(restoreRememberedSession).not.toHaveBeenCalled();
  });

  it("discovers accounts only after explicit interaction", async () => {
    renderLogin();

    await discover();

    expect(await screen.findByRole("button", {
      name: account.email,
    })).toBeInTheDocument();

    expect(rememberedSessionService.list).toHaveBeenCalledTimes(1);
    expect(restoreRememberedSession).not.toHaveBeenCalled();
  });

  it("restores only the selected account", async () => {
    renderLogin();

    await discover();

    await userEvent.click(await screen.findByRole("button", {
      name: account.email,
    }));

    expect(restoreRememberedSession)
      .toHaveBeenCalledExactlyOnceWith(account.sessionId);

    expect(login).not.toHaveBeenCalled();
  });

  it("handles an empty remembered account response", async () => {
    vi.mocked(rememberedSessionService.list)
      .mockResolvedValue([]);

    renderLogin();

    await discover();

    expect(await screen.findByText(
      "No remembered accounts are available on this device.",
    )).toBeInTheDocument();
  });

  it("automatically dismisses the empty state after eight seconds and allows rediscovery", async () => {
    vi.useFakeTimers();

    try {
      vi.mocked(rememberedSessionService.list).mockResolvedValue([]);

      renderLogin();

      const button = screen.getByRole("button", {
        name: "Use a remembered account",
      });

      await act(async () => {
        fireEvent.click(button);
        await Promise.resolve();
        await Promise.resolve();
      });

      expect(screen.getByText(
        "No remembered accounts are available on this device.",
      )).toBeInTheDocument();

      await act(async () => {
        await vi.advanceTimersByTimeAsync(8000);
      });

      expect(screen.queryByText(
        "No remembered accounts are available on this device.",
      )).not.toBeInTheDocument();

      expect(button).toBeInTheDocument();
      expect(button).toBeEnabled();

      await act(async () => {
        fireEvent.click(button);
        await Promise.resolve();
        await Promise.resolve();
      });

      expect(screen.getByText(
        "No remembered accounts are available on this device.",
      )).toBeInTheDocument();

      expect(rememberedSessionService.list).toHaveBeenCalledTimes(2);
    } finally {
      vi.useRealTimers();
    }
  });
  it("automatically dismisses the empty remembered-account message after eight seconds", async () => {
    vi.useFakeTimers();

    try {
      vi.mocked(rememberedSessionService.list).mockResolvedValue([]);

      renderLogin();

      fireEvent.click(
        screen.getByRole("button", {
          name: "Use a remembered account",
        }),
      );

      await act(async () => {
        await Promise.resolve();
        await Promise.resolve();
      });

      const emptyState =
        "No remembered accounts are available on this device.";

      expect(screen.getByText(emptyState)).toBeInTheDocument();

      await act(async () => {
        await vi.advanceTimersByTimeAsync(8000);
      });

      expect(screen.queryByText(emptyState)).not.toBeInTheDocument();
    } finally {
      vi.useRealTimers();
    }
  });
  it("handles discovery failure", async () => {
    vi.mocked(rememberedSessionService.list)
      .mockRejectedValue(new Error("Unavailable"));

    renderLogin();

    await discover();

    expect(await screen.findByText(
      "Unable to retrieve remembered accounts. Please try again.",
    )).toBeInTheDocument();
  });

  it("handles rejected session restoration", async () => {
    restoreRememberedSession.mockRejectedValue(
      new Error("Unauthorized"),
    );

    renderLogin();

    await discover();

    await userEvent.click(await screen.findByRole("button", {
      name: account.email,
    }));

    expect(await screen.findByText(
      "Unable to restore this account. Please sign in again.",
    )).toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: account.email,
    })).not.toBeInTheDocument();
  });

  it("clears entered passwords before restoring an account", async () => {
    renderLogin();

    await userEvent.type(
      screen.getByLabelText("Password"),
      "TemporaryPassword!2026",
    );

    await discover();

    await userEvent.click(await screen.findByRole("button", {
      name: account.email,
    }));

    expect(screen.getByLabelText("Password")).toHaveValue("");
  });
});
