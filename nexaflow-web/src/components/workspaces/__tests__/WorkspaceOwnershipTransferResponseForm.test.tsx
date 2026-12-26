import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import WorkspaceOwnershipTransferResponseForm from "../WorkspaceOwnershipTransferResponseForm";

function renderForm() {
  const accept = vi.fn().mockResolvedValue(true);
  const decline = vi.fn().mockResolvedValue(true);

  render(
    <WorkspaceOwnershipTransferResponseForm
      workspaceName="Example workspace"
      submitting={false}
      onAccept={accept}
      onDecline={decline}
    />,
  );

  return { accept, decline };
}

describe("ownership recipient consent form", () => {
  it("requires explicit consent and a password", () => {
    renderForm();

    const button = screen.getByRole("button", {
      name: "Accept ownership",
    });

    expect(button).toBeDisabled();

    fireEvent.change(
      screen.getByLabelText(/Confirm your current password/),
      { target: { value: "password" } },
    );

    expect(button).toBeDisabled();

    fireEvent.click(screen.getByRole("checkbox"));

    expect(button).toBeEnabled();
  });

  it("clears the password and consent after acceptance", async () => {
    const { accept } = renderForm();

    const password = screen.getByLabelText(/Confirm your current password/);

    fireEvent.change(password, {
      target: { value: " password " },
    });

    fireEvent.click(screen.getByRole("checkbox"));

    fireEvent.click(screen.getByRole("button", {
      name: "Accept ownership",
    }));

    await waitFor(() =>
      expect(accept).toHaveBeenCalledExactlyOnceWith(" password "),
    );

    expect(password).toHaveValue("");
    expect(screen.getByRole("checkbox")).not.toBeChecked();
  });

  it("declines without requesting a password", async () => {
    const { accept, decline } = renderForm();

    fireEvent.click(screen.getByRole("button", {
      name: "Decline transfer",
    }));

    await waitFor(() =>
      expect(decline).toHaveBeenCalledExactlyOnceWith(),
    );

    expect(accept).not.toHaveBeenCalled();
  });
});
