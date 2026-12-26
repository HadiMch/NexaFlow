import { clearAccountHistory } from "../../services/accountSelectionHistory";
import { rememberedSessionService } from "../../services/rememberedSessionService";

vi.mock("../../services/rememberedSessionService", () => ({
  rememberedSessionService: {
    list: vi.fn(),
  },
}));

import { clearAccountAddition } from "../../services/accountAdditionSession";
import { act, renderHook, waitFor } from "@testing-library/react";
import { AxiosError } from "axios";
import { beforeEach, afterEach, describe, expect, it, vi } from "vitest";

import useAuthSession from "../../hooks/useAuthSession";
import { authService } from "../../services/authService";
import {
  clearAccountSession,
  getSelectedAccountSession,
} from "../../services/apiSecurity/accountSessionSelection";
import { clearWorkspace } from "../../services/workspaceSelection";
import { mockUser } from "./authTestUtils";

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

const unauthorized = new AxiosError(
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

describe("Remembered account restoration", () => {
  beforeEach(() => {
    clearAccountHistory();
    clearAccountAddition();
    vi.resetAllMocks();
    clearAccountSession();
    clearWorkspace();

    vi.mocked(authService.getCurrentUser)
      .mockRejectedValue(unauthorized);

    vi.mocked(authService.logout).mockResolvedValue();
  });

  afterEach(() => {
    clearAccountAddition();
    clearAccountSession();
    clearWorkspace();
  });

  async function initialize() {
    const hook = renderHook(() => useAuthSession());

    await waitFor(() => {
      expect(hook.result.current.status).toBe("anonymous");
    });

    return hook;
  }

  it("restores a server-validated remembered session", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.email).toBe(mockUser.email);
    expect(getSelectedAccountSession()).toBe(mockUser.sessionId);
  });

  it("switches between two server-validated remembered accounts", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    const secondUser = {
      ...mockUser,
      id: "second-account",
      email: "second@example.com",
      sessionId: "abcdef1234567890abcdef1234567890",
    };

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(secondUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        secondUser.sessionId,
      );
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.id).toBe(secondUser.id);
    expect(result.current.user?.email).toBe(secondUser.email);
    expect(getSelectedAccountSession()).toBe(secondUser.sessionId);
    expect(authService.logout).not.toHaveBeenCalled();
  });

  it("clears the previous identity when account switching is rejected", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    vi.mocked(authService.getCurrentUser)
      .mockRejectedValueOnce(unauthorized);

    await act(async () => {
      await expect(
        result.current.restoreRememberedSession!(
          "abcdef1234567890abcdef1234567890",
        ),
      ).rejects.toThrow();
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getSelectedAccountSession()).toBeNull();
  });

  it("hides the previous account during server verification", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    const secondUser = {
      ...mockUser,
      id: "second-account",
      email: "second@example.com",
      sessionId: "abcdef1234567890abcdef1234567890",
    };

    let resolveSession!: (value: typeof secondUser) => void;

    vi.mocked(authService.getCurrentUser)
      .mockReturnValueOnce(
        new Promise((resolve) => {
          resolveSession = resolve;
        }),
      );

    let switching!: Promise<void>;

    act(() => {
      switching = result.current.restoreRememberedSession!(
        secondUser.sessionId,
      );
    });

    expect(result.current.status).toBe("loading");
    expect(result.current.user).toBeNull();

    await act(async () => {
      resolveSession(secondUser);
      await switching;
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.id).toBe(secondUser.id);
  });

  it("detaches the current account without revoking its session", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    act(() => {
      result.current.beginAddAccount();
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getSelectedAccountSession()).toBeNull();
    expect(authService.logout).not.toHaveBeenCalled();
  });

  it("adds another account and restores the previous account without logout", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    act(() => {
      result.current.beginAddAccount();
    });

    const secondUser = {
      ...mockUser,
      id: "second-account",
      email: "second@example.com",
      sessionId: "abcdef1234567890abcdef1234567890",
    };

    vi.mocked(authService.login)
      .mockResolvedValueOnce(secondUser);

    await act(async () => {
      await result.current.login({
        email: secondUser.email,
        password: "Synthetic-Test-Password!",
        rememberMe: true,
      });
    });

    expect(result.current.user?.id).toBe(secondUser.id);
    expect(getSelectedAccountSession()).toBe(secondUser.sessionId);

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.id).toBe(mockUser.id);
    expect(getSelectedAccountSession()).toBe(mockUser.sessionId);
    expect(authService.logout).not.toHaveBeenCalled();
  });

  it("rejects adding another account while anonymous", async () => {
    const { result } = await initialize();

    expect(() => {
      result.current.beginAddAccount();
    }).toThrow();

    expect(authService.logout).not.toHaveBeenCalled();
  });

  it("restores the previous account when account addition is cancelled", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    act(() => {
      result.current.beginAddAccount();
    });

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.cancelAddAccount();
    });

    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.id).toBe(mockUser.id);
    expect(getSelectedAccountSession()).toBe(mockUser.sessionId);
    expect(authService.logout).not.toHaveBeenCalled();
  });

  it("does not restore an expired previous account", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    act(() => {
      result.current.beginAddAccount();
    });

    vi.mocked(authService.getCurrentUser)
      .mockRejectedValueOnce(unauthorized);

    await act(async () => {
      await expect(
        result.current.cancelAddAccount(),
      ).rejects.toThrow();
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getSelectedAccountSession()).toBeNull();
  });

  it("automatically restores the previous account after logout", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(mockUser.sessionId);
    });

    const secondUser = {
      ...mockUser,
      id: "second-account",
      email: "second@example.com",
      sessionId: "abcdef1234567890abcdef1234567890",
    };

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(secondUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(secondUser.sessionId);
    });

    vi.mocked(authService.logout).mockResolvedValueOnce(undefined);

    vi.mocked(rememberedSessionService.list).mockResolvedValueOnce([
      {
        sessionId: mockUser.sessionId,
        email: mockUser.email,
        expiresAt: "2099-01-01T00:00:00Z",
      },
    ]);

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.logout();
    });

    expect(authService.logout).toHaveBeenCalledTimes(1);
    expect(result.current.status).toBe("authenticated");
    expect(result.current.user?.id).toBe(mockUser.id);
    expect(getSelectedAccountSession()).toBe(mockUser.sessionId);
  });

  it("returns to anonymous when the last account signs out", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser);

    await act(async () => {
      await result.current.restoreRememberedSession!(mockUser.sessionId);
    });

    vi.mocked(authService.logout).mockResolvedValueOnce(undefined);

    await act(async () => {
      await result.current.logout();
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getSelectedAccountSession()).toBeNull();
  });

  it("rejects invalid identifiers without changing selection", async () => {
    const { result } = await initialize();

    await act(async () => {
      await expect(
        result.current.restoreRememberedSession!("invalid"),
      ).rejects.toThrow();
    });

    expect(getSelectedAccountSession()).toBeNull();
    expect(result.current.status).toBe("anonymous");
  });

  it("clears selection when the server rejects restoration", async () => {
    const { result } = await initialize();

    await act(async () => {
      await expect(
        result.current.restoreRememberedSession!(
          mockUser.sessionId,
        ),
      ).rejects.toThrow();
    });

    expect(getSelectedAccountSession()).toBeNull();
    expect(result.current.status).toBe("anonymous");
  });

  it("rejects a response belonging to another session", async () => {
    const { result } = await initialize();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce({
        ...mockUser,
        sessionId: "abcdef1234567890abcdef1234567890",
      });

    await act(async () => {
      await expect(
        result.current.restoreRememberedSession!(
          mockUser.sessionId,
        ),
      ).rejects.toThrow();
    });

    expect(getSelectedAccountSession()).toBeNull();
    expect(result.current.status).toBe("anonymous");
  });

  it("does not restore an outdated session after logout", async () => {
    const { result } = await initialize();

    let resolveSession!: (value: typeof mockUser) => void;

    const pending = new Promise<typeof mockUser>((resolve) => {
      resolveSession = resolve;
    });

    vi.mocked(authService.getCurrentUser)
      .mockReturnValueOnce(pending);

    let restoration!: Promise<void>;

    act(() => {
      restoration = result.current.restoreRememberedSession!(
        mockUser.sessionId,
      );
    });

    await act(async () => {
      await result.current.logout();
    });

    await act(async () => {
      resolveSession(mockUser);
      await restoration;
    });

    expect(result.current.status).toBe("anonymous");
    expect(result.current.user).toBeNull();
    expect(getSelectedAccountSession()).toBeNull();
  });
});
