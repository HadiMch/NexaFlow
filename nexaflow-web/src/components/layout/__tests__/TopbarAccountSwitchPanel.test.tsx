import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import TopbarAccountSwitchPanel from "../TopbarAccountSwitchPanel";

const mocks = vi.hoisted(() => ({
  load: vi.fn(),
  restore: vi.fn(),
  accounts: [
    {
      sessionId: "current-session",
      email: "current@example.com",
    },
    {
      sessionId: "other-session",
      email: "other@example.com",
    },
  ],
}));

vi.mock("../../../context/AuthContext", () => ({
  useAuth: () => ({
    user: { sessionId: "current-session" },
    restoreRememberedSession: mocks.restore,
  }),
}));

vi.mock("../../../hooks/useRememberedAccounts", () => ({
  default: () => ({
    accounts: mocks.accounts,
    loading: false,
    loaded: true,
    error: null,
    load: mocks.load,
  }),
}));

describe("Topbar account switching", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mocks.restore.mockResolvedValue(undefined);
  });

  it("loads accounts only when the switching panel mounts", () => {
    render(
      <TopbarAccountSwitchPanel
        onBack={vi.fn()}
        onComplete={vi.fn()}
      />,
    );

    expect(mocks.load).toHaveBeenCalledTimes(1);
  });

  it("excludes the current session", () => {
    render(
      <TopbarAccountSwitchPanel
        onBack={vi.fn()}
        onComplete={vi.fn()}
      />,
    );

    expect(screen.queryByText("current@example.com"))
      .not.toBeInTheDocument();

    expect(screen.getByText("other@example.com"))
      .toBeInTheDocument();
  });

  it("restores the selected account", async () => {
    const onComplete = vi.fn();

    render(
      <TopbarAccountSwitchPanel
        onBack={vi.fn()}
        onComplete={onComplete}
      />,
    );

    fireEvent.click(screen.getByText("other@example.com"));

    await waitFor(() => {
      expect(mocks.restore)
        .toHaveBeenCalledWith("other-session");

      expect(onComplete).toHaveBeenCalledTimes(1);
    });
  });

  it("handles switching failure", async () => {
    mocks.restore.mockRejectedValueOnce(new Error("Rejected"));

    render(
      <TopbarAccountSwitchPanel
        onBack={vi.fn()}
        onComplete={vi.fn()}
      />,
    );

    fireEvent.click(screen.getByText("other@example.com"));

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to switch account");
  });

  it("returns to the main account menu", () => {
    const onBack = vi.fn();

    render(
      <TopbarAccountSwitchPanel
        onBack={onBack}
        onComplete={vi.fn()}
      />,
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Switch account" }),
    );

    expect(onBack).toHaveBeenCalledTimes(1);
  });

  it("focuses the back button when opened", () => {
    render(
      <TopbarAccountSwitchPanel
        onBack={vi.fn()}
        onComplete={vi.fn()}
      />,
    );

    expect(
      screen.getByRole("button", { name: "Switch account" }),
    ).toHaveFocus();
  });
});
