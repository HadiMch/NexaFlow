import { act, render } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import EmailChangeVerificationLifecycle from "../EmailChangeVerificationLifecycle";

import {
  captureEmailChangeVerification,
  clearEmailChangeVerification,
  getEmailChangeVerification,
} from "../../services/emailChangeVerificationSession";


import { useAuth } from "../../context/AuthContext";
import type { AuthContextValue } from "../../context/AuthContext";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

function createAuth(
  userId: string | null,
): AuthContextValue {
  return {
    status: userId ? "authenticated" : "anonymous",
    user: userId
      ? {
          sessionId: "1234567890abcdef1234567890abcdef", id: userId,
          email: `${userId}@example.com`,
          workspaces: [],
        }
      : null,
    login: vi.fn(),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

const PATH = "/account/confirm-email-change";
const REQUEST_ID = "27e40bd7-36d1-48b7-9fb4-808bc85d2c01";
const TOKEN = "Synthetic_Base64Url-Token123";

describe("verification authentication lifecycle", () => {
  beforeEach(() => {
    vi.mocked(useAuth).mockReturnValue(createAuth(null));

    clearEmailChangeVerification();

    window.history.replaceState(
      null,
      "",
      `${PATH}#requestId=${REQUEST_ID}&token=${TOKEN}`,
    );

    captureEmailChangeVerification();
  });

  afterEach(() => {
    clearEmailChangeVerification();
    window.history.replaceState(null, "", "/");
  });

  function lifecycleTree() {
    return (
      <MemoryRouter initialEntries={[PATH]}>
        <EmailChangeVerificationLifecycle />
      </MemoryRouter>
    );
  }

  it("preserves credentials during initial anonymous startup", () => {
    render(lifecycleTree());

    expect(getEmailChangeVerification()?.token).toBe(TOKEN);
  });

  it("preserves credentials during initial successful login", () => {
    const { rerender } = render(lifecycleTree());

    vi.mocked(useAuth).mockReturnValue(createAuth("user-a"));

    rerender(lifecycleTree());

    expect(getEmailChangeVerification()?.token).toBe(TOKEN);
  });

  it("clears credentials after logout", () => {
    vi.mocked(useAuth).mockReturnValue(createAuth("user-a"));

    const { rerender } = render(lifecycleTree());

    vi.mocked(useAuth).mockReturnValue(createAuth(null));

    rerender(lifecycleTree());

    expect(getEmailChangeVerification()).toBeNull();
  });

  it("clears credentials when the authenticated account changes", () => {
    vi.mocked(useAuth).mockReturnValue(createAuth("user-a"));

    const { rerender } = render(lifecycleTree());

    vi.mocked(useAuth).mockReturnValue(createAuth("user-b"));

    rerender(lifecycleTree());

    expect(getEmailChangeVerification()).toBeNull();
  });

  it("retains credentials when the same identity is refreshed", () => {
    vi.mocked(useAuth).mockReturnValue(createAuth("user-a"));

    const { rerender } = render(lifecycleTree());

    vi.mocked(useAuth).mockReturnValue(createAuth("user-a"));

    rerender(lifecycleTree());

    expect(getEmailChangeVerification()?.token).toBe(TOKEN);
  });

  it("clears credentials when the browser document is hidden by navigation", () => {
    render(lifecycleTree());

    act(() => {
      window.dispatchEvent(new Event("pagehide"));
    });

    expect(getEmailChangeVerification()).toBeNull();
  });
});
