import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMemberEmailAddForm from "../WorkspaceMemberEmailAddForm";
import { workspaceService } from "../../../services/workspaceService";

vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    addMemberByEmail: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";

const member = {
  userId: "member-123",
  email: "member@example.com",
  role: "Member" as const,
  joinedAt: "2026-11-30T10:00:00Z",
};

describe("WorkspaceMemberEmailAddForm", () => {
  const onAdded = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();
  });

  function renderForm() {
    return render(
      <WorkspaceMemberEmailAddForm
        workspaceId={workspaceId}
        onAdded={onAdded}
      />,
    );
  }

  async function submit(email: string) {
    const user = userEvent.setup();

    await user.type(
      screen.getByRole("textbox", { name: /Member email/i }),
      email,
    );

    await user.click(
      screen.getByRole("button", { name: "Add by Email" }),
    );
  }

  it("adds a member and refreshes the list", async () => {
    vi.mocked(workspaceService.addMemberByEmail)
      .mockResolvedValue(member);

    renderForm();

    await submit("member@example.com");

    expect(workspaceService.addMemberByEmail)
      .toHaveBeenCalledWith(workspaceId, "member@example.com");

    await waitFor(() => {
      expect(onAdded).toHaveBeenCalledOnce();
    });

    expect(screen.getByRole("status"))
      .toHaveTextContent("Member added successfully.");

    expect(screen.getByRole("textbox", { name: /Member email/i }))
      .toHaveValue("");
  });

  it("disables submission for an empty email", () => {
    renderForm();

    expect(screen.getByRole("button", { name: "Add by Email" }))
      .toBeDisabled();

    expect(workspaceService.addMemberByEmail)
      .not.toHaveBeenCalled();
  });

  it("rejects malformed email through form validation", async () => {
    renderForm();

    await submit("invalid-email");

    expect(workspaceService.addMemberByEmail)
      .not.toHaveBeenCalled();
  });

  it("shows a generic error without exposing account details", async () => {
    vi.mocked(workspaceService.addMemberByEmail)
      .mockRejectedValue(new Error("Forbidden"));

    renderForm();

    await submit("member@example.com");

    expect(await screen.findByRole("alert"))
      .toHaveTextContent("Unable to add this member.");

    expect(onAdded).not.toHaveBeenCalled();
  });

  it("blocks duplicate submission while saving", async () => {
    let resolveRequest!: (value: typeof member) => void;

    vi.mocked(workspaceService.addMemberByEmail)
      .mockReturnValue(new Promise((resolve) => {
        resolveRequest = resolve;
      }));

    renderForm();

    await submit("member@example.com");

    expect(screen.getByRole("button", { name: "Add by Email" }))
      .toBeDisabled();

    expect(screen.getByRole("textbox", { name: /Member email/i }))
      .toBeDisabled();

    resolveRequest(member);

    await waitFor(() => {
      expect(onAdded).toHaveBeenCalledOnce();
    });

    expect(workspaceService.addMemberByEmail)
      .toHaveBeenCalledOnce();
  });
});
