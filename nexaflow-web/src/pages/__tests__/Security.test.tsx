import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import Security from "../Security";

vi.mock("../../context/AuthContext", () => ({
  useAuth: () => ({
    user: { id: "security-user", workspaces: [] },
    status: "authenticated",
  }),
}));

vi.mock("../../hooks/useSessionGeneration", () => ({
  default: () => 1,
}));

vi.mock("../../components/account/AccountPasswordForm", () => ({
  default: () => <h2>Change password</h2>,
}));

vi.mock("../../components/account/AccountConnectedAccountsPanel", () => ({
  default: () => <h2>Connected accounts</h2>,
}));

vi.mock("../../components/account/AccountMfaPanel", () => ({
  default: () => <h2>Two-factor authentication</h2>,
}));

vi.mock("../../components/account/AccountPasskeysPanel", () => ({
  default: () => <h2>Passkeys</h2>,
}));

vi.mock("../../components/account/AccountSessionsPanel", () => ({
  default: () => <h2>Sessions and devices</h2>,
}));

vi.mock("../../components/account/AccountSecurityActivityPanel", () => ({
  default: () => <h2>Security activity</h2>,
}));

function renderSecurity(path = "/security") {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <Security />
    </MemoryRouter>,
  );
}

describe("Security page integration", () => {
  it("renders the dedicated Security page", () => {
    renderSecurity();

    expect(
      screen.getByRole("heading", { name: "Security", level: 1 }),
    ).toBeInTheDocument();
  });

  it.each([
    "Password",
    "Connected accounts",
    "Two-factor authentication",
    "Passkeys",
    "Sessions and devices",
    "Security activity",
  ])("renders the %s panel", (name) => {
    renderSecurity();
    expect(screen.getByRole("heading", { name })).toBeInTheDocument();
  });

  it.each([
    "Profile photo",
    "Personal information",
    "Change email address",
    "Account overview",
    "Deactivate account",
  ])("does not render the %s account panel", (name) => {
    renderSecurity();

    expect(
      screen.queryByRole("heading", { name }),
    ).not.toBeInTheDocument();
  });

  it.each([
    "password",
    "connected-accounts",
    "mfa",
    "passkeys",
    "sessions",
    "security-activity",
  ])("highlights the requested %s section", (section) => {
    const original = Element.prototype.scrollIntoView;

    Element.prototype.scrollIntoView = vi.fn();

    try {
      renderSecurity(`/security?section=${section}`);

      const target = document.getElementById(
        `account-section-${section}`,
      );

      expect(target).toHaveClass("nf-search-target");
      expect(document.querySelectorAll(".nf-search-target")).toHaveLength(1);
      expect(Element.prototype.scrollIntoView).toHaveBeenCalled();
    } finally {
      Element.prototype.scrollIntoView = original;
    }
  });
});
