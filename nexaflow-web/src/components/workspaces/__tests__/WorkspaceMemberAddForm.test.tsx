import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import WorkspaceMemberAddForm from "../WorkspaceMemberAddForm";
import { workspaceService } from "../../../services/workspaceService";

vi.mock("../../../services/workspaceService", () => ({
  workspaceService: {
    addMember: vi.fn(),
  },
}));

const workspaceId = "11111111-1111-4111-8111-111111111111";
const ownerId = "owner-123";

const addedMember = {
  userId: "member-456",
  email: "member@example.com",
  role: "Member" as const,
  joinedAt: "2026-11-23T10:00:00Z",
};

describe("WorkspaceMemberAddForm", () => {
  const onAdded = vi.fn();

  beforeEach(() => {
    vi.resetAllMocks();
  });

  function renderForm() {
    return render(
      <WorkspaceMemberAddForm
        workspaceId={workspaceId}
        currentUserId={ownerId}
        onAdded={onAdded}
      />,
    );
  }

  it("adds an existing user and refreshes the member list", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.addMember)
      .mockResolvedValue(addedMember);

    renderForm();

    await user.type(
      screen.getByRole("textbox", { name: /User ID/i }),
      "member-456",
    );

    await user.click(
      screen.getByRole("button", { name: "Add Member" }),
    );

    await waitFor(() => {
      expect(workspaceService.addMember).toHaveBeenCalledWith(
        workspaceId,
        "member-456",
      );
    });

    await waitFor(() => {
      expect(onAdded).toHaveBeenCalledOnce();
    });

    expect(
      screen.getByText("Member added successfully."),
    ).toBeInTheDocument();
  });

  it("trims whitespace before submission", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.addMember)
      .mockResolvedValue(addedMember);

    renderForm();

    await user.type(
      screen.getByRole("textbox", { name: /User ID/i }),
      "  member-456  ",
    );

    await user.click(
      screen.getByRole("button", { name: "Add Member" }),
    );

    await waitFor(() => {
      expect(workspaceService.addMember).toHaveBeenCalledWith(
        workspaceId,
        "member-456",
      );
    });
  });

  it("prevents adding the current user", async () => {
    const user = userEvent.setup();

    renderForm();

    await user.type(
      screen.getByRole("textbox", { name: /User ID/i }),
      ownerId,
    );

    expect(
      screen.getByRole("button", { name: "Add Member" }),
    ).toBeDisabled();

    expect(workspaceService.addMember).not.toHaveBeenCalled();
  });

  it("shows an error when the API rejects an addition", async () => {
    const user = userEvent.setup();

    vi.mocked(workspaceService.addMember)
      .mockRejectedValue(new Error("Forbidden"));

    renderForm();

    await user.type(
      screen.getByRole("textbox", { name: /User ID/i }),
      "member-456",
    );

    await user.click(
      screen.getByRole("button", { name: "Add Member" }),
    );

    expect(
      await screen.findByRole("alert"),
    ).toHaveTextContent("Unable to add this member");

    expect(onAdded).not.toHaveBeenCalled();
  });

  it("blocks duplicate submissions while saving", async () => {
    const user = userEvent.setup();

    let resolveRequest!: (value: typeof addedMember) => void;

    const pendingRequest = new Promise<typeof addedMember>(
      (resolve) => {
        resolveRequest = resolve;
      },
    );

    vi.mocked(workspaceService.addMember)
      .mockReturnValue(pendingRequest);

    renderForm();

    await user.type(
      screen.getByRole("textbox", { name: /User ID/i }),
      "member-456",
    );

    await user.click(
      screen.getByRole("button", { name: "Add Member" }),
    );

    await waitFor(() => {
      expect(workspaceService.addMember).toHaveBeenCalledOnce();
    });

    expect(
      screen.getByRole("button", { name: "Add Member" }),
    ).toBeDisabled();

    resolveRequest(addedMember);

    await waitFor(() => {
      expect(onAdded).toHaveBeenCalledOnce();
    });

    expect(workspaceService.addMember).toHaveBeenCalledOnce();
  });
});
