import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import AccountSessionsPanel from "../AccountSessionsPanel";
import { accountSessionService } from "../../../services/accountSessionService";

import {
  currentSession,
  otherSession,
} from "./accountSessionTestUtils";

vi.mock("../../../services/accountSessionService", () => ({
  accountSessionService: {
    list: vi.fn(),
    revoke: vi.fn(),
    revokeOthers: vi.fn(),
  },
}));

describe("AccountSessionsPanel display", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountSessionService.list)
      .mockResolvedValue([currentSession, otherSession]);
  });

  it("displays the current session and other devices", async () => {
    render(<AccountSessionsPanel />);

    expect(
      await screen.findByText("Microsoft Edge · Windows"),
    ).toBeInTheDocument();

    expect(
      screen.getByText("Chrome · Android"),
    ).toBeInTheDocument();

    expect(
      screen.getByText("Current session"),
    ).toBeInTheDocument();
  });

  it("displays loading while fetching sessions", () => {
    vi.mocked(accountSessionService.list)
      .mockImplementation(() => new Promise(() => {}));

    render(<AccountSessionsPanel />);

    expect(
      screen.getByText("Loading your sessions..."),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Refresh sessions" }),
    ).toBeDisabled();
  });

  it("displays an empty state", async () => {
    vi.mocked(accountSessionService.list).mockResolvedValue([]);

    render(<AccountSessionsPanel />);

    expect(
      await screen.findByText("No active sessions found."),
    ).toBeInTheDocument();
  });

  it("displays a safe error when loading fails", async () => {
    vi.mocked(accountSessionService.list)
      .mockRejectedValue(new Error("Internal diagnostic"));

    render(<AccountSessionsPanel />);

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to load your sessions.",
    );

    expect(
      screen.queryByText("Internal diagnostic"),
    ).not.toBeInTheDocument();
  });

  it("allows refreshing sessions", async () => {
    const user = userEvent.setup();

    render(<AccountSessionsPanel />);

    await screen.findByText("Current session");

    await user.click(
      screen.getByRole("button", { name: "Refresh sessions" }),
    );

    expect(accountSessionService.list).toHaveBeenCalledTimes(2);
  });

  it("hides bulk revocation when only the current session exists", async () => {
    vi.mocked(accountSessionService.list)
      .mockResolvedValue([currentSession]);

    render(<AccountSessionsPanel />);

    await screen.findByText("Current session");

    expect(
      screen.queryByRole("button", {
        name: "Sign out all other sessions",
      }),
    ).not.toBeInTheDocument();
  });
});
