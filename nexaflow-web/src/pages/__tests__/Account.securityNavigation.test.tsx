import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter, Routes, Route, useLocation } from "react-router";
import Account from "../Account";

vi.mock("../../context/AuthContext", () => ({
  useAuth: () => ({
    status: "authenticated",
    user: { id: "account-user", workspaces: [] },
  }),
}));

vi.mock("../../hooks/useSessionGeneration", () => ({
  default: () => 1,
}));

function Destination() {
  const location = useLocation();
  return <div>{location.pathname + location.search}</div>;
}

describe("Legacy account security navigation", () => {
  it.each([
    "password",
    "connected-accounts",
    "mfa",
    "passkeys",
    "sessions",
    "security-activity",
  ])("redirects the legacy %s section", async (section) => {
    render(
      <MemoryRouter initialEntries={[`/account?section=${section}`]}>
        <Routes>
          <Route path="/account" element={<Account />} />
          <Route path="/security" element={<Destination />} />
        </Routes>
      </MemoryRouter>,
    );

    expect(
      await screen.findByText(`/security?section=${section}`),
    ).toBeInTheDocument();
  });
});
