import { describe, expect, it, vi } from "vitest";
import { act, renderHook, waitFor } from "@testing-library/react";
import { AxiosError } from "axios";

import useAuthSession from "../../hooks/useAuthSession";
import { authService } from "../../services/authService";
import { accountPasskeyService } from "../../services/accountPasskeyService";
import { getSelectedAccountSession } from "../../services/apiSecurity/accountSessionSelection";

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
    completeMfa: vi.fn(),
  },
}));

vi.mock("../../services/accountPasskeyService", () => ({
  accountPasskeyService: {
    authenticate: vi.fn(),
  },
}));

function unauthorizedError(): AxiosError {
  return new AxiosError(
    "Unauthorized",
    "ERR_BAD_RESPONSE",
    undefined,
    undefined,
    {
      data: {},
      status: 401,
      statusText: "Unauthorized",
      headers: {},
      config: { headers: {} } as never,
    },
  );
}

describe("AuthProvider passkey authentication", () => {
  it("applies the authenticated passkey session through the existing lifecycle", async () => {
    const authenticatedUser = {
      id: "passkey-user",
      email: "passkey@example.com",
      sessionId: "1234567890abcdef1234567890abcdef",
      workspaces: [],
    };

    vi.mocked(authService.getCurrentUser).mockRejectedValue(
      unauthorizedError(),
    );

    vi.mocked(accountPasskeyService.authenticate).mockResolvedValue(
      authenticatedUser,
    );

    const { result } = renderHook(() => useAuthSession());

    await waitFor(() => {
      expect(result.current.status).toBe("anonymous");
    });

    await act(async () => {
      await result.current.loginWithPasskey();
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user).toEqual(authenticatedUser);

    expect(getSelectedAccountSession()).toBe(
      authenticatedUser.sessionId,
    );
  });

  it("does not authenticate when passkey verification fails", async () => {
    vi.mocked(authService.getCurrentUser).mockRejectedValue(
      unauthorizedError(),
    );

    vi.mocked(accountPasskeyService.authenticate).mockRejectedValue(
      new Error("Passkey sign-in was cancelled."),
    );

    const { result } = renderHook(() => useAuthSession());

    await waitFor(() => {
      expect(result.current.status).toBe("anonymous");
    });

    await expect(
      act(async () => {
        await result.current.loginWithPasskey();
      }),
    ).rejects.toThrow("Passkey sign-in was cancelled.");

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
  });

  it.each([false, true])(
    "forwards the explicit persistence preference: %s",
    async (rememberMe) => {
      vi.clearAllMocks();

      const authenticatedUser = {
        id: "passkey-user",
        email: "passkey@example.com",
        sessionId: "1234567890abcdef1234567890abcdef",
        workspaces: [],
      };

      vi.mocked(authService.getCurrentUser)
        .mockRejectedValue(unauthorizedError());

      vi.mocked(accountPasskeyService.authenticate)
        .mockResolvedValue(authenticatedUser);

      const { result } = renderHook(() => useAuthSession());

      await waitFor(() => {
        expect(result.current.status).toBe("anonymous");
      });

      await act(async () => {
        await result.current.loginWithPasskey!(rememberMe);
      });

      if (rememberMe) {
        expect(accountPasskeyService.authenticate)
          .toHaveBeenCalledExactlyOnceWith(true);
      } else {
        expect(accountPasskeyService.authenticate)
          .toHaveBeenCalledExactlyOnceWith();
      }

      expect(result.current.status).toBe("authenticated");
    },
  );
});
