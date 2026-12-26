import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import WorkspaceOwnershipTransferForm from "../WorkspaceOwnershipTransferForm";
import type { WorkspaceMember } from "../../../services/workspaceService";

const recipients: WorkspaceMember[] = [
  {
    userId: "recipient",
    email: "recipient@example.com",
    role: "Member",
    joinedAt: "",
  },
];

describe("ownership issuance form", () => {
  it("requires recipient selection and password confirmation", () => {
    render(
      <WorkspaceOwnershipTransferForm
        recipients={recipients}
        submitting={false}
        onSubmit={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", {
      name: "Request ownership transfer",
    })).toBeDisabled();
  });

  it("submits the original password and immediately clears it", async () => {
    const submit = vi.fn().mockResolvedValue(true);

    render(
      <WorkspaceOwnershipTransferForm
        recipients={recipients}
        submitting={false}
        onSubmit={submit}
      />,
    );

    fireEvent.change(screen.getByRole("combobox"), {
      target: { value: "recipient" },
    });

    const password = screen.getByLabelText(/Confirm your current password/);

    fireEvent.change(password, {
      target: { value: " password " },
    });

    fireEvent.click(screen.getByRole("button", {
      name: "Request ownership transfer",
    }));

    await waitFor(() => expect(submit).toHaveBeenCalledExactlyOnceWith(
      "recipient", " password ",
    ));

    expect(password).toHaveValue("");
  });

  it("does not offer issuance without eligible recipients", () => {
    render(
      <WorkspaceOwnershipTransferForm
        recipients={[]}
        submitting={false}
        onSubmit={vi.fn()}
      />,
    );

    expect(screen.getByText(
      "No eligible ownership recipients are available.",
    )).toBeInTheDocument();

    expect(screen.queryByRole("button")).not.toBeInTheDocument();
  });
});
