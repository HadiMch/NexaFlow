import { render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";

import LoginRoute from "../LoginRoute";
import { useAuth } from "../../context/AuthContext";

import {
  getEmailChangeVerification,
} from "../../services/emailChangeVerificationSession";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

vi.mock("../../services/emailChangeVerificationSession", () => ({
  getEmailChangeVerification: vi.fn(),
}));

vi.mock("../../pages/Login", () => ({
  default: () => <div>Login form</div>,
}));

const PATH = "/account/confirm-email-change";

function renderRoute(from?: string) {
  return render(
    <MemoryRouter initialEntries={[
      {
        pathname: "/login",
        state: { from },
      },
    ]}>
      <Routes>
        <Route path="/login" element={<LoginRoute />} />
        <Route path="/" element={<div>Dashboard destination</div>} />
        <Route path={PATH} element={<div>Verification destination</div>} />
      </Routes>
    </MemoryRouter>,
  );
}

describe("Email change login return", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    vi.mocked(useAuth).mockReturnValue({
      status: "authenticated",
      user: {
        sessionId: "1234567890abcdef1234567890abcdef", id: "account-user",
        email: "current@example.com",
        workspaces: [],
      },
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    vi.mocked(getEmailChangeVerification).mockReturnValue({
      requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
      token: "Synthetic_Base64Url-Token123",
    });
  });

  it("returns to verification after successful authentication", async () => {
    renderRoute(PATH);

    expect(await screen.findByText(
      "Verification destination",
    )).toBeInTheDocument();
  });

  it("returns to the dashboard when verification is missing", async () => {
    vi.mocked(getEmailChangeVerification).mockReturnValue(null);

    renderRoute(PATH);

    expect(await screen.findByText(
      "Dashboard destination",
    )).toBeInTheDocument();
  });

  it("preserves ordinary dashboard navigation", async () => {
    renderRoute();

    expect(await screen.findByText(
      "Dashboard destination",
    )).toBeInTheDocument();
  });

  it.each([
    "https://external.example.com",
    "//external.example.com",
    "/account/confirm-email-change?token=untrusted",
    "/account/confirm-email-change#token=untrusted",
  ])("rejects unexpected return destination %s", async (from) => {
    renderRoute(from);

    expect(await screen.findByText(
      "Dashboard destination",
    )).toBeInTheDocument();
  });

  it("displays login for anonymous users", async () => {
    vi.mocked(useAuth).mockReturnValue({
      status: "anonymous",
      user: null,
      login: vi.fn(),
      logout: vi.fn(),
      refreshSession: vi.fn(),
    });

    renderRoute(PATH);

    expect(await screen.findByText(
      "Login form",
    )).toBeInTheDocument();
  });
});
