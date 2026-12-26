import { StrictMode } from "react";
import { act, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { MemoryRouter, Route, Routes } from "react-router";

import { useAuth, type AuthContextValue } from "../../context/AuthContext";
import Login from "../Login";

vi.mock("../../context/AuthContext", () => ({
  useAuth: vi.fn(),
}));

function mockAuth(): AuthContextValue {
  return {
    user: null,
    status: "anonymous",
    login: vi.fn().mockResolvedValue(undefined),
    logout: vi.fn(),
    refreshSession: vi.fn(),
  };
}

describe("Login external authentication feedback", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("automatically dismisses unlinked Google or Microsoft account feedback", async () => {
    vi.useFakeTimers();

    try {
      vi.mocked(useAuth).mockReturnValue(mockAuth());

      render(
        <MemoryRouter
          initialEntries={["/login?externalAuthentication=not-linked"]}
        >
          <Routes>
            <Route path="/login" element={<Login />} />
          </Routes>
        </MemoryRouter>,
      );

      expect(screen.getByRole("alert")).toHaveTextContent(
        "link your Google or Microsoft account",
      );

      expect(screen.getByRole("alert")).toHaveTextContent(
        "Account Settings",
      );

      await act(async () => {
        vi.advanceTimersByTime(8000);
      });

      expect(screen.queryByRole("alert")).not.toBeInTheDocument();
    } finally {
      vi.useRealTimers();
    }
  });
});

describe("external MFA handoff regression", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("exchanges the MFA handoff only once under StrictMode", async () => {
    const beginExternalMfa = vi.fn().mockResolvedValue(undefined);

    vi.mocked(useAuth).mockReturnValue({
      ...mockAuth(),
      beginExternalMfa,
    });

    render(
      <StrictMode>
        <MemoryRouter
          initialEntries={["/login?externalAuthentication=mfa-required"]}
        >
          <Routes>
            <Route path="/login" element={<Login />} />
          </Routes>
        </MemoryRouter>
      </StrictMode>,
    );

    await waitFor(() => {
      expect(beginExternalMfa).toHaveBeenCalledTimes(1);
    });

    await waitFor(() => {
      expect(
        screen.queryByText("Preparing two-step verification..."),
      ).not.toBeInTheDocument();
    });
  });

  it("fails safely when the external MFA challenge is unavailable", async () => {
    const beginExternalMfa = vi.fn().mockRejectedValue(
      new Error("Challenge unavailable"),
    );

    vi.mocked(useAuth).mockReturnValue({
      ...mockAuth(),
      beginExternalMfa,
    });

    render(
      <MemoryRouter
        initialEntries={["/login?externalAuthentication=mfa-required"]}
      >
        <Routes>
          <Route path="/login" element={<Login />} />
        </Routes>
      </MemoryRouter>,
    );

    expect(
      await screen.findByText(
        "Verification expired or unavailable. Please sign in again.",
      ),
    ).toBeInTheDocument();

    expect(beginExternalMfa).toHaveBeenCalledTimes(1);
  });
});
