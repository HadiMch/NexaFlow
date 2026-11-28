import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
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

describe("AccountSessionsPanel revocation", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountSessionService.list)
      .mockResolvedValue([currentSession, otherSession]);

    vi.mocked(accountSessionService.revoke)
      .mockResolvedValue(undefined);

    vi.mocked(accountSessionService.revokeOthers)
      .mockResolvedValue(undefined);
  });

  it("requires confirmation before revoking a session", async () => {
    const user = userEvent.setup();

    render(<AccountSessionsPanel />);

    await user.click(
      await screen.findByRole("button", { name: "Revoke session" }),
    );

    expect(accountSessionService.revoke).not.toHaveBeenCalled();

    expect(
      screen.getByRole("button", { name: "Confirm sign out" }),
    ).toBeInTheDocument();
  });

  it("cancels revocation without sending a mutation", async () => {
    const user = userEvent.setup();

    render(<AccountSessionsPanel />);

    await user.click(
      await screen.findByRole("button", { name: "Revoke session" }),
    );

    await user.click(
      screen.getByRole("button", { name: "Cancel" }),
    );

    expect(accountSessionService.revoke).not.toHaveBeenCalled();

    expect(
      screen.queryByRole("button", { name: "Confirm sign out" }),
    ).not.toBeInTheDocument();
  });

  it("revokes the selected remote session and refreshes the list", async () => {
    const user = userEvent.setup();

    vi.mocked(accountSessionService.list)
      .mockResolvedValueOnce([currentSession, otherSession])
      .mockResolvedValueOnce([currentSession]);

    render(<AccountSessionsPanel />);

    await user.click(
      await screen.findByRole("button", { name: "Revoke session" }),
    );

    await user.click(
      screen.getByRole("button", { name: "Confirm sign out" }),
    );

    await waitFor(() => {
      expect(accountSessionService.revoke)
        .toHaveBeenCalledExactlyOnceWith(otherSession);
    });

    expect(
      await screen.findByText("The selected session has been revoked."),
    ).toBeInTheDocument();

    await waitFor(() => {
      expect(
        screen.queryByText("Chrome · Android"),
      ).not.toBeInTheDocument();
    });
  });

  it("warns before revoking the current session", async () => {
    const user = userEvent.setup();

    render(<AccountSessionsPanel />);

    await user.click(
      await screen.findByRole("button", { name: /^sign out$/i }),
    );

    expect(
      screen.getByText(
        "You will be signed out of your current session.",
      ),
    ).toBeInTheDocument();
  });

  it("confirms bulk revocation and preserves the current session", async () => {
    const user = userEvent.setup();

    vi.mocked(accountSessionService.list)
      .mockResolvedValueOnce([currentSession, otherSession])
      .mockResolvedValueOnce([currentSession]);

    render(<AccountSessionsPanel />);

    await user.click(
      await screen.findByRole("button", {
        name: "Sign out all other sessions",
      }),
    );

    expect(accountSessionService.revokeOthers).not.toHaveBeenCalled();

    await user.click(
      screen.getByRole("button", { name: "Confirm sign out" }),
    );

    await waitFor(() => {
      expect(accountSessionService.revokeOthers).toHaveBeenCalledOnce();
    });

    expect(
      await screen.findByText("All other sessions have been signed out."),
    ).toBeInTheDocument();

    expect(
      await screen.findByText("Current session"),
    ).toBeInTheDocument();
  });

  it("does not report success when revocation fails", async () => {
    const user = userEvent.setup();

    vi.mocked(accountSessionService.revoke)
      .mockRejectedValue(new Error("Internal diagnostic"));

    render(<AccountSessionsPanel />);

    await user.click(
      await screen.findByRole("button", { name: "Revoke session" }),
    );

    await user.click(
      screen.getByRole("button", { name: "Confirm sign out" }),
    );

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Unable to confirm session revocation.",
    );

    expect(
      screen.queryByText("The selected session has been revoked."),
    ).not.toBeInTheDocument();
  });
});
