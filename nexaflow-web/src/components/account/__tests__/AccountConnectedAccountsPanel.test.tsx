import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";

import AccountConnectedAccountsPanel from "../AccountConnectedAccountsPanel";
import { externalAuthenticationService } from "../../../services/externalAuthenticationService";

vi.mock("../../../services/externalAuthenticationService", () => ({
  externalAuthenticationService: {
    getProviders: vi.fn(),
    listLinkedAccounts: vi.fn(),
    startLink: vi.fn(),
    unlink: vi.fn(),
  },
}));

describe("AccountConnectedAccountsPanel", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(externalAuthenticationService.getProviders)
      .mockResolvedValue({
        google: true,
        microsoft: true,
      });

    vi.mocked(externalAuthenticationService.listLinkedAccounts)
      .mockResolvedValue([
        {
          provider: "google",
          displayName: "hadi@example.com",
        },
      ]);

    vi.mocked(externalAuthenticationService.unlink)
      .mockResolvedValue(undefined);

    vi.mocked(externalAuthenticationService.startLink)
      .mockResolvedValue(
        "/api/auth/external/google/link/launch/0123456789abcdef0123456789abcdef",
      );
  });

  it("loads provider availability and connected accounts", async () => {
    render(<AccountConnectedAccountsPanel />);

    expect(
      await screen.findByText("Connected as hadi@example.com"),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Disconnect" }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Connect Microsoft" }),
    ).toBeInTheDocument();
  });

  it("asks for confirmation before disconnecting an account", async () => {
    render(<AccountConnectedAccountsPanel />);

    await screen.findByText("Connected as hadi@example.com");

    fireEvent.click(
      screen.getByRole("button", { name: "Disconnect" }),
    );

    expect(
      screen.getByRole("dialog", {
        name: "Confirm disconnect Google",
      }),
    ).toBeInTheDocument();

    expect(externalAuthenticationService.unlink)
      .not.toHaveBeenCalled();
  });

  it("cancels disconnection without contacting the server", async () => {
    render(<AccountConnectedAccountsPanel />);

    await screen.findByText("Connected as hadi@example.com");

    fireEvent.click(
      screen.getByRole("button", { name: "Disconnect" }),
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Cancel" }),
    );

    expect(externalAuthenticationService.unlink)
      .not.toHaveBeenCalled();

    expect(screen.queryByRole("dialog"))
      .not.toBeInTheDocument();
  });

  it("disconnects the provider after confirmation", async () => {
    render(<AccountConnectedAccountsPanel />);

    await screen.findByText("Connected as hadi@example.com");

    fireEvent.click(
      screen.getByRole("button", { name: "Disconnect" }),
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Confirm disconnect" }),
    );

    await waitFor(() => {
      expect(externalAuthenticationService.unlink)
        .toHaveBeenCalledWith("google");
    });

    expect(
      await screen.findByText("Google was disconnected successfully."),
    ).toBeInTheDocument();

    expect(screen.getAllByText("Not connected")).toHaveLength(2);
  });

  it("explains when the server prevents disconnecting the last method", async () => {
    vi.mocked(externalAuthenticationService.unlink)
      .mockRejectedValueOnce({
        isAxiosError: true,
        response: {
          status: 409,
          data: {
            code: "LastAuthenticationMethod",
          },
        },
      });

    render(<AccountConnectedAccountsPanel />);

    await screen.findByText("Connected as hadi@example.com");

    fireEvent.click(
      screen.getByRole("button", { name: "Disconnect" }),
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Confirm disconnect" }),
    );

    expect(
      await screen.findByRole("alert"),
    ).toHaveTextContent(
      /add a password, another connected provider, or a passkey/i,
    );

    expect(
      screen.getByText("Connected as hadi@example.com"),
    ).toBeInTheDocument();
  });

  it("does not offer connection when a provider is unavailable", async () => {
    vi.mocked(externalAuthenticationService.getProviders)
      .mockResolvedValue({
        google: false,
        microsoft: true,
      });

    vi.mocked(externalAuthenticationService.listLinkedAccounts)
      .mockResolvedValue([]);

    render(<AccountConnectedAccountsPanel />);

    expect(
      await screen.findByText("Provider unavailable"),
    ).toBeInTheDocument();

    expect(
      screen.queryByRole("button", { name: "Connect Google" }),
    ).not.toBeInTheDocument();

    expect(
      screen.getByRole("button", { name: "Connect Microsoft" }),
    ).toBeInTheDocument();
  });

  it("displays a loading error when account retrieval fails", async () => {
    vi.mocked(externalAuthenticationService.getProviders)
      .mockRejectedValueOnce(new Error("Request failed"));

    render(<AccountConnectedAccountsPanel />);

    expect(
      await screen.findByRole("alert"),
    ).toHaveTextContent(/unable to load connected accounts/i);
  });
});
