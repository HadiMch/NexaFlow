import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act, cleanup, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import {
  workspaceInvitationService,
} from "../../services/workspaceInvitationService";

import {
  clearWorkspaceInvitation,
  getWorkspaceInvitation,
} from "../../services/workspaceInvitationVerificationSession";

import {
  selectAccountSession,
  clearAccountSession,
} from "../../services/apiSecurity/accountSessionSelection";

import {
  resetSessionExpiration,
} from "../../services/apiSecurity/sessionEvents";

import type {
  WorkspaceInvitationResponse,
} from "../../types/workspaceInvitation";

import {
  captureInvitation,
  createAuth,
  credentials,
  invitationPage,
  preview,
  renderInvitationPage,
} from "./workspaceInvitationPageTestUtils";

vi.mock("../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    preview: vi.fn(),
    respond: vi.fn(),
  },
}));

describe("WorkspaceInvitation security", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspaceInvitation();

    selectAccountSession(
      "1234567890abcdef1234567890abcdef",
    );

    captureInvitation();

    vi.mocked(workspaceInvitationService.preview)
      .mockResolvedValue(preview);
  });

  afterEach(() => {
    cleanup();
    clearWorkspaceInvitation();
    clearAccountSession();
    window.history.replaceState(null, "", "/");
  });

  it("preserves successful acceptance after session refresh", async () => {
    const user = userEvent.setup();
    const auth = createAuth();

    vi.mocked(auth.refreshSession).mockImplementation(async () => {
      resetSessionExpiration();
    });

    vi.mocked(workspaceInvitationService.respond)
      .mockResolvedValue({ status: "Accepted" });

    renderInvitationPage(auth);

    await user.click(await screen.findByRole("button", {
      name: "Accept Invitation",
    }));

    expect(await screen.findByRole("heading", {
      name: "Invitation accepted",
    })).toBeInTheDocument();

    expect(getWorkspaceInvitation()).toBeNull();
  });

  it("discards a successful response from an outdated session", async () => {
    const user = userEvent.setup();

    let resolveResponse!: (
      result: WorkspaceInvitationResponse,
    ) => void;

    vi.mocked(workspaceInvitationService.respond)
      .mockReturnValue(new Promise((resolve) => {
        resolveResponse = resolve;
      }));

    const auth = createAuth();

    renderInvitationPage(auth);

    await user.click(await screen.findByRole("button", {
      name: "Accept Invitation",
    }));

    await act(async () => {
      selectAccountSession(
        "abcdef1234567890abcdef1234567890",
      );

      resolveResponse({ status: "Accepted" });
    });

    expect(auth.refreshSession).not.toHaveBeenCalled();

    expect(screen.queryByRole("heading", {
      name: "Invitation accepted",
    })).not.toBeInTheDocument();
  });

  it("does not submit an old preview under another session", async () => {
    const user = userEvent.setup();

    renderInvitationPage();

    const accept = await screen.findByRole("button", {
      name: "Accept Invitation",
    });

    selectAccountSession(
      "abcdef1234567890abcdef1234567890",
    );

    await user.click(accept);

    expect(workspaceInvitationService.respond)
      .not.toHaveBeenCalled();
  });

  it("does not show completion to another authenticated account", async () => {
    const user = userEvent.setup();

    const auth = createAuth();

    vi.mocked(workspaceInvitationService.respond)
      .mockResolvedValue({ status: "Declined" });

    const { rerender } = renderInvitationPage(auth);

    await user.click(await screen.findByRole("button", {
      name: "Decline Invitation",
    }));

    await screen.findByRole("heading", {
      name: "Invitation declined",
    });

    const other = createAuth();

    other.user = {
      ...other.user!,
      id: "another-account",
      sessionId: "abcdef1234567890abcdef1234567890",
    };

    selectAccountSession(other.user.sessionId);

    rerender(invitationPage(other));

    expect(screen.queryByRole("heading", {
      name: "Invitation declined",
    })).not.toBeInTheDocument();
  });

  it("prevents duplicate and conflicting recipient decisions", async () => {
    const user = userEvent.setup();

    let resolveResponse!: (
      result: WorkspaceInvitationResponse,
    ) => void;

    vi.mocked(workspaceInvitationService.respond)
      .mockReturnValue(new Promise((resolve) => {
        resolveResponse = resolve;
      }));

    renderInvitationPage();

    await user.click(await screen.findByRole("button", {
      name: "Accept Invitation",
    }));

    expect(screen.getByRole("button", {
      name: "Accept Invitation",
    })).toBeDisabled();

    expect(screen.getByRole("button", {
      name: "Decline Invitation",
    })).toBeDisabled();

    expect(workspaceInvitationService.respond)
      .toHaveBeenCalledExactlyOnceWith(
        credentials.invitationId,
        credentials.token,
        true,
      );

    await act(async () => {
      resolveResponse({ status: "Accepted" });
    });
  });
});
