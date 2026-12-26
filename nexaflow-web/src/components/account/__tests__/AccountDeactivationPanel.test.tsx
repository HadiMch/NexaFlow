import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";

import AccountDeactivationPanel from "../AccountDeactivationPanel";
import { accountDeactivationService } from "../../../services/accountDeactivationService";
import { accountPasskeyService } from "../../../services/accountPasskeyService";

vi.mock("../../../services/accountDeactivationService", () => ({
  accountDeactivationService: {
    deactivate: vi.fn(),
  },
}));

vi.mock("../../../services/accountPasskeyService", () => ({
  accountPasskeyService: {
    isSupported: vi.fn(),
    authenticateForDeactivation: vi.fn(),
  },
}));

vi.mock("../../ui/ConfirmDialog", () => ({
  default: ({
    open,
    title,
    confirmLabel,
    loading,
    onConfirm,
    onCancel,
  }: {
    open: boolean;
    title: string;
    confirmLabel: string;
    loading: boolean;
    onConfirm: () => void;
    onCancel: () => void;
  }) =>
    open ? (
      <div role="alertdialog" aria-label={title}>
        <button onClick={onCancel}>Cancel</button>
        <button disabled={loading} onClick={onConfirm}>
          {confirmLabel}
        </button>
      </div>
    ) : null,
}));

describe("AccountDeactivationPanel", () => {
  const proof = {
    ceremonyId: "ceremony-1",
    assertionResponse: { id: "credential-1" },
  };

  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountPasskeyService.isSupported).mockReturnValue(true);
    vi.mocked(accountPasskeyService.authenticateForDeactivation)
      .mockResolvedValue(proof as never);

    vi.mocked(accountDeactivationService.deactivate)
      .mockResolvedValue(undefined);
  });

  it("requires a password before allowing deactivation", () => {
    render(<AccountDeactivationPanel />);

    expect(
      screen.getByRole("button", {
        name: "Continue with password / MFA",
      }),
    ).toBeDisabled();

    expect(
      screen.getByRole("button", {
        name: "Continue with passkey",
      }),
    ).toBeDisabled();
  });

  it("requires explicit confirmation before submitting", () => {
    render(<AccountDeactivationPanel />);

    fireEvent.change(screen.getByLabelText("Confirm your password"), {
      target: { value: "ValidPassword123!" },
    });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Continue with password / MFA",
      }),
    );

    expect(
      screen.getByRole("alertdialog", {
        name: "Confirm account deactivation",
      }),
    ).toBeInTheDocument();

    expect(accountDeactivationService.deactivate).not.toHaveBeenCalled();
  });

  it("cancels deactivation without contacting the server", () => {
    render(<AccountDeactivationPanel />);

    fireEvent.change(screen.getByLabelText("Confirm your password"), {
      target: { value: "ValidPassword123!" },
    });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Continue with password / MFA",
      }),
    );

    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));

    expect(accountDeactivationService.deactivate).not.toHaveBeenCalled();
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
  });

  it("submits password and authenticator recovery-code verification", async () => {
    render(<AccountDeactivationPanel />);

    fireEvent.change(screen.getByLabelText("Confirm your password"), {
      target: { value: "ValidPassword123!" },
    });

    fireEvent.change(
      screen.getByLabelText("Authenticator or recovery code"),
      { target: { value: "RECOVERY-CODE-123" } },
    );

    fireEvent.click(screen.getByRole("checkbox"));

    fireEvent.click(
      screen.getByRole("button", {
        name: "Continue with password / MFA",
      }),
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Deactivate account" }),
    );

    await waitFor(() => {
      expect(accountDeactivationService.deactivate).toHaveBeenCalledWith({
        password: "ValidPassword123!",
        code: "RECOVERY-CODE-123",
        useRecoveryCode: true,
        passkeyCeremonyId: undefined,
        passkeyAssertion: undefined,
        confirmDeactivation: true,
      });
    });

    expect(
      accountPasskeyService.authenticateForDeactivation,
    ).not.toHaveBeenCalled();
  });

  it("completes passkey verification before submitting deactivation", async () => {
    render(<AccountDeactivationPanel />);

    fireEvent.change(screen.getByLabelText("Confirm your password"), {
      target: { value: "ValidPassword123!" },
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Continue with passkey" }),
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Deactivate account" }),
    );

    await waitFor(() => {
      expect(
        accountPasskeyService.authenticateForDeactivation,
      ).toHaveBeenCalledOnce();
    });

    await waitFor(() => {
      expect(accountDeactivationService.deactivate).toHaveBeenCalledWith({
        password: "ValidPassword123!",
        code: undefined,
        useRecoveryCode: false,
        passkeyCeremonyId: "ceremony-1",
        passkeyAssertion: proof.assertionResponse,
        confirmDeactivation: true,
      });
    });
  });

  it("displays workspace ownership rejection", async () => {
    vi.mocked(accountDeactivationService.deactivate).mockRejectedValue(
      Object.assign(new Error("Conflict"), {
        isAxiosError: true,
        response: {
          status: 409,
          data: { code: "workspace_ownership_required" },
        },
      }),
    );

    render(<AccountDeactivationPanel />);

    fireEvent.change(screen.getByLabelText("Confirm your password"), {
      target: { value: "ValidPassword123!" },
    });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Continue with password / MFA",
      }),
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Deactivate account" }),
    );

    expect(
      await screen.findByRole("alert"),
    ).toHaveTextContent(/transfer ownership of every workspace/i);
  });

  it("handles cancelled passkey verification without deactivating", async () => {
    vi.mocked(accountPasskeyService.authenticateForDeactivation)
      .mockRejectedValue(new Error("Passkey ceremony cancelled"));

    render(<AccountDeactivationPanel />);

    fireEvent.change(screen.getByLabelText("Confirm your password"), {
      target: { value: "ValidPassword123!" },
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Continue with passkey" }),
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Deactivate account" }),
    );

    expect(
      await screen.findByRole("alert"),
    ).toHaveTextContent(/passkey verification was cancelled/i);

    expect(accountDeactivationService.deactivate).not.toHaveBeenCalled();
  });

  it("hides passkey option when browser support is unavailable", () => {
    vi.mocked(accountPasskeyService.isSupported).mockReturnValue(false);

    render(<AccountDeactivationPanel />);

    expect(
      screen.queryByRole("button", { name: "Continue with passkey" }),
    ).not.toBeInTheDocument();
  });
});
