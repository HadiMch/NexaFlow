import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import {
  workspaceInvitationService,
} from "../../services/workspaceInvitationService";

import {
  clearWorkspaceInvitation,
  getWorkspaceInvitation,
} from "../../services/workspaceInvitationVerificationSession";

import {
  captureInvitation,
  createAuth,
  credentials,
  preview,
  renderInvitationPage,
} from "./workspaceInvitationPageTestUtils";

vi.mock("../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    preview: vi.fn(),
    respond: vi.fn(),
  },
}));

describe("WorkspaceInvitation page", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspaceInvitation();
    captureInvitation();

    vi.mocked(workspaceInvitationService.preview)
      .mockResolvedValue(preview);
  });

  afterEach(() => {
    cleanup();
    clearWorkspaceInvitation();
    window.history.replaceState(null, "", "/");
  });

  it("requires authentication before previewing", () => {
    renderInvitationPage(createAuth("anonymous"));

    expect(screen.getByRole("link", {
      name: "Continue to sign in",
    })).toBeInTheDocument();

    expect(workspaceInvitationService.preview)
      .not.toHaveBeenCalled();
  });

  it("handles unavailable credentials", () => {
    clearWorkspaceInvitation();

    renderInvitationPage();

    expect(screen.getByText(/Invitation link unavailable/))
      .toBeInTheDocument();

    expect(workspaceInvitationService.preview)
      .not.toHaveBeenCalled();
  });

  it("previews invitations for users without workspaces", async () => {
    renderInvitationPage();

    expect(await screen.findByText(preview.workspaceName))
      .toBeInTheDocument();

    expect(workspaceInvitationService.preview)
      .toHaveBeenCalledWith(
        credentials.invitationId,
        credentials.token,
      );

    expect(screen.getByRole("button", {
      name: "Accept Invitation",
    })).toBeEnabled();
  });

  it.each([true, false])(
    "requires an explicit recipient decision: %s",
    async (accept) => {
      const user = userEvent.setup();
      const auth = createAuth();

      vi.mocked(workspaceInvitationService.respond)
        .mockResolvedValue({
          status: accept ? "Accepted" : "Declined",
        });

      renderInvitationPage(auth);

      await screen.findByText(preview.workspaceName);

      expect(workspaceInvitationService.respond)
        .not.toHaveBeenCalled();

      await user.click(screen.getByRole("button", {
        name: accept
          ? "Accept Invitation"
          : "Decline Invitation",
      }));

      expect(await screen.findByRole("heading", {
        name: accept
          ? "Invitation accepted"
          : "Invitation declined",
      })).toBeInTheDocument();

      expect(workspaceInvitationService.respond)
        .toHaveBeenCalledExactlyOnceWith(
          credentials.invitationId,
          credentials.token,
          accept,
        );

      expect(getWorkspaceInvitation()).toBeNull();

      expect(auth.refreshSession)
        .toHaveBeenCalledTimes(accept ? 1 : 0);
    },
  );

  it("does not offer acceptance to existing members", async () => {
    vi.mocked(workspaceInvitationService.preview)
      .mockResolvedValue({
        ...preview,
        alreadyMember: true,
      });

    renderInvitationPage();

    expect(await screen.findByText(
      "You are already a member of this workspace.",
    )).toBeInTheDocument();

    expect(screen.queryByRole("button", {
      name: "Accept Invitation",
    })).not.toBeInTheDocument();
  });

  it("blocks decisions when preview fails", async () => {
    vi.mocked(workspaceInvitationService.preview)
      .mockRejectedValue(new Error("Internal details"));

    renderInvitationPage();

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("This invitation is unavailable.");

    expect(screen.queryByRole("button", {
      name: "Accept Invitation",
    })).not.toBeInTheDocument();

    expect(workspaceInvitationService.respond)
      .not.toHaveBeenCalled();
  });

  it("rejects preview results for a different invitation", async () => {
    vi.mocked(workspaceInvitationService.preview)
      .mockResolvedValue({
        ...preview,
        invitationId: "different-invitation",
      });

    renderInvitationPage();

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("This invitation is unavailable.");

    expect(screen.queryByText(preview.workspaceName))
      .not.toBeInTheDocument();
  });

  it("retains credentials after a failed response", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceInvitationService.respond)
      .mockRejectedValue(new Error("Conflict"));

    renderInvitationPage();

    await user.click(await screen.findByRole("button", {
      name: "Accept Invitation",
    }));

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to respond to this invitation.");

    expect(getWorkspaceInvitation()).toEqual(credentials);
  });

  it("clears credentials when cancelling", async () => {
    const user = userEvent.setup();

    renderInvitationPage();

    await screen.findByText(preview.workspaceName);

    await user.click(screen.getByRole("button", {
      name: "Cancel",
    }));

    expect(getWorkspaceInvitation()).toBeNull();

    expect(await screen.findByText("Workspaces destination"))
      .toBeInTheDocument();

    expect(workspaceInvitationService.respond)
      .not.toHaveBeenCalled();
  });
});
