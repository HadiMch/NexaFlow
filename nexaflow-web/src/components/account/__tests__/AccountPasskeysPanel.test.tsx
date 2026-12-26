import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";

import AccountPasskeysPanel from "../AccountPasskeysPanel";
import { accountPasskeyService } from "../../../services/accountPasskeyService";

vi.mock("../../../services/accountPasskeyService", () => ({
  accountPasskeyService: {
    isSupported: vi.fn(),
    list: vi.fn(),
    enroll: vi.fn(),
    revoke: vi.fn(),
    rename: vi.fn(),
  },
}));

const passkey = {
  id: "passkey-1",
  name: "My laptop",
  createdAt: "2026-12-01T10:00:00Z",
  lastUsedAt: null,
};

describe("AccountPasskeysPanel", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(accountPasskeyService.isSupported).mockReturnValue(true);
    vi.mocked(accountPasskeyService.list).mockResolvedValue([passkey]);
    vi.mocked(accountPasskeyService.enroll).mockResolvedValue({
      id: "passkey-new",
      name: "New device",
      createdAt: "2026-12-08T10:00:00Z",
    });
    vi.mocked(accountPasskeyService.rename).mockResolvedValue(undefined);
    vi.mocked(accountPasskeyService.revoke).mockResolvedValue(undefined);
  });

  it("loads and displays registered passkeys", async () => {
    render(<AccountPasskeysPanel />);

    expect(await screen.findByText("My laptop")).toBeInTheDocument();
    expect(accountPasskeyService.list).toHaveBeenCalled();
  });

  it("asks for confirmation before revoking a passkey", async () => {
    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Revoke" }));

    expect(
      screen.getByRole("dialog", {
        name: "Confirm passkey revocation",
      }),
    ).toBeInTheDocument();

    expect(accountPasskeyService.revoke).not.toHaveBeenCalled();
  });

  it("cancels revocation without contacting the server", async () => {
    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Revoke" }));
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));

    expect(accountPasskeyService.revoke).not.toHaveBeenCalled();
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });

  it("revokes the selected passkey after confirmation", async () => {
    vi.mocked(accountPasskeyService.list)
      .mockResolvedValueOnce([passkey])
      .mockResolvedValueOnce([]);

    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Revoke" }));
    fireEvent.click(screen.getByRole("button", { name: "Confirm revoke" }));

    await waitFor(() => {
      expect(accountPasskeyService.revoke).toHaveBeenCalledWith("passkey-1");
    });

    await waitFor(() => {
      expect(screen.queryByText("My laptop")).not.toBeInTheDocument();
    });

    expect(screen.getByText("Passkey revoked successfully.")).toBeInTheDocument();
  });

  it("keeps the original name visible while editing a passkey", async () => {
    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Rename" }));

    expect(screen.getByText("My laptop")).toBeInTheDocument();
    expect(screen.getByLabelText("Rename passkey")).toHaveValue("My laptop");
    expect(screen.queryByLabelText("New passkey name")).not.toBeInTheDocument();
  });
  it("allows a registered passkey to be renamed", async () => {
    vi.mocked(accountPasskeyService.rename).mockResolvedValue(undefined);

    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Rename" }));

    fireEvent.change(screen.getByLabelText("Rename passkey"), {
      target: { value: "Personal desktop" },
    });

    fireEvent.click(screen.getByRole("button", { name: "Save name" }));

    await waitFor(() => {
      expect(accountPasskeyService.rename).toHaveBeenCalledWith(
        "passkey-1",
        "Personal desktop",
      );
    });

    expect(await screen.findByText("Personal desktop")).toBeInTheDocument();
  });

  it("preserves the original name when the server rejects renaming", async () => {
    vi.mocked(accountPasskeyService.rename).mockRejectedValue(
      new Error("Request failed"),
    );

    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Rename" }));

    fireEvent.change(screen.getByLabelText("Rename passkey"), {
      target: { value: "Changed name" },
    });

    fireEvent.click(screen.getByRole("button", { name: "Save name" }));

    expect(
      await screen.findByText(/unable to rename this passkey/i),
    ).toBeInTheDocument();

    expect(screen.getByText("My laptop")).toBeInTheDocument();
  });

  it("rejects whitespace-only names", async () => {
    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Rename" }));

    fireEvent.change(screen.getByLabelText("Rename passkey"), {
      target: { value: "   " },
    });

    expect(
      screen.getByRole("button", { name: "Save name" }),
    ).toBeDisabled();

    expect(accountPasskeyService.rename).not.toHaveBeenCalled();
  });
  it("cancels passkey renaming without modifying the server", async () => {
    render(<AccountPasskeysPanel />);

    await screen.findByText("My laptop");

    fireEvent.click(screen.getByRole("button", { name: "Rename" }));
    fireEvent.change(screen.getByLabelText("Rename passkey"), {
      target: { value: "Temporary name" },
    });

    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));

    expect(screen.getByText("My laptop")).toBeInTheDocument();
    expect(accountPasskeyService.rename).not.toHaveBeenCalled();
  });
  it("does not allow passkey enrollment with an empty name", async () => {
    vi.mocked(accountPasskeyService.list).mockResolvedValue([]);

    render(<AccountPasskeysPanel />);

    expect(
      await screen.findByText(/have not registered any passkeys/i),
    ).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Add passkey" }));

    expect(screen.getByRole("dialog", {
      name: "Add a passkey",
    })).toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Create passkey" }),
    ).toBeDisabled();

    expect(accountPasskeyService.enroll).not.toHaveBeenCalled();
  });
});
