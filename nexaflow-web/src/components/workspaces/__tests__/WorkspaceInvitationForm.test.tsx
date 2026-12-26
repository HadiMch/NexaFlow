import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceInvitationForm from "../WorkspaceInvitationForm";

import {
  workspaceInvitationService,
} from "../../../services/workspaceInvitationService";

vi.mock("../../../services/workspaceInvitationService", () => ({
  workspaceInvitationService: {
    issue: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";

describe("WorkspaceInvitationForm", () => {
  const onRequested = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();
  });

  function renderForm() {
    render(
      <WorkspaceInvitationForm
        workspaceId={workspaceId}
        onRequested={onRequested}
      />,
    );
  }

  async function submit(email: string) {
    const user = userEvent.setup();

    await user.type(
      screen.getByRole("textbox", { name: /Recipient email/i }),
      email,
    );

    await user.click(
      screen.getByRole("button", { name: "Send Invitation" }),
    );
  }

  it("requests an invitation and refreshes management", async () => {
    vi.mocked(workspaceInvitationService.issue)
      .mockResolvedValue(undefined);

    renderForm();

    await submit("member@example.com");

    expect(workspaceInvitationService.issue)
      .toHaveBeenCalledWith(workspaceId, "member@example.com");

    await waitFor(() => {
      expect(onRequested).toHaveBeenCalledOnce();
    });

    expect(screen.getByRole("status"))
      .toHaveTextContent(
        "Invitation request submitted for member@example.com. The invitation will be sent by email if eligible. Ask the recipient to check their inbox or spam folder.",
      );

    expect(screen.getByRole("textbox"))
      .toHaveValue("");
  });

  it("disables empty submissions", () => {
    renderForm();

    expect(screen.getByRole("button", {
      name: "Send Invitation",
    })).toBeDisabled();
  });

  it("rejects malformed email addresses", async () => {
    renderForm();

    await submit("invalid-email");

    expect(workspaceInvitationService.issue)
      .not.toHaveBeenCalled();
  });

  it("shows a generic failure message", async () => {
    vi.mocked(workspaceInvitationService.issue)
      .mockRejectedValue(new Error("Internal details"));

    renderForm();

    await submit("member@example.com");

    const alert = await screen.findByRole("alert");

    expect(alert).toHaveTextContent(
      "Unable to request an invitation.",
    );

    expect(alert).not.toHaveTextContent("Internal details");
    expect(onRequested).not.toHaveBeenCalled();
  });

  it.each([
    [503, "Workspace invitations are temporarily unavailable."],
    [403, "You do not have permission to invite workspace members."],
    [429, "Too many invitation requests. Please try again later."],
    [409, "The invitation request conflicted with another change. Please retry."],
  ])("handles HTTP %i safely", async (status, message) => {
    vi.mocked(workspaceInvitationService.issue)
      .mockRejectedValue({
        isAxiosError: true,
        response: {
          status,
          data: { message: "Sensitive internal details" },
        },
      });

    renderForm();

    await submit("member@example.com");

    const alert = await screen.findByRole("alert");

    expect(alert).toHaveTextContent(message);
    expect(alert).not.toHaveTextContent("Sensitive internal details");
    expect(onRequested).not.toHaveBeenCalled();
  });

  it("prevents duplicate submissions", async () => {
    let resolveRequest!: () => void;

    vi.mocked(workspaceInvitationService.issue)
      .mockReturnValue(new Promise<void>((resolve) => {
        resolveRequest = resolve;
      }));

    renderForm();

    await submit("member@example.com");

    expect(screen.getByRole("button", {
      name: "Send Invitation",
    })).toBeDisabled();

    expect(screen.getByRole("textbox")).toBeDisabled();

    resolveRequest();

    await waitFor(() => {
      expect(onRequested).toHaveBeenCalledOnce();
    });

    expect(workspaceInvitationService.issue)
      .toHaveBeenCalledOnce();
  });
});
