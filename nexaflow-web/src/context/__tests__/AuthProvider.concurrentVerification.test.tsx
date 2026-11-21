import { beforeEach, describe, expect, it, vi } from "vitest";
import { act, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { AxiosError } from "axios";

import { authService } from "../../services/authService";
import { broadcastSessionEnd } from "../../services/sessionBroadcast";
import {
  clearWorkspace,
  getWorkspaceId,
} from "../../services/workspaceSelection";
import { mockUser, renderProvider } from "./authTestUtils";

const broadcastState = vi.hoisted(() => ({
  listeners: [] as Array<() => void>,
}));

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

vi.mock("../../services/sessionBroadcast", () => ({
  broadcastSessionEnd: vi.fn(),

  subscribeToSessionBroadcast: vi.fn((listener: () => void) => {
    broadcastState.listeners.push(listener);

    return () => {
      broadcastState.listeners = broadcastState.listeners.filter(
        (item) => item !== listener,
      );
    };
  }),
}));

function unauthorized(): AxiosError {
  return new AxiosError(
    "Unauthorized",
    "ERR_BAD_RESPONSE",
    undefined,
    undefined,
    {
      status: 401,
      statusText: "Unauthorized",
      data: {},
      headers: {},
      config: { headers: {} } as never,
    },
  );
}

function receiveSessionEnd(): void {
  for (const listener of [...broadcastState.listeners]) {
    listener();
  }
}

function deferredVerification() {
  let resolve!: (user: typeof mockUser) => void;
  let reject!: (reason: unknown) => void;

  const promise = new Promise<typeof mockUser>((res, rej) => {
    resolve = res;
    reject = rej;
  });

  return { promise, resolve, reject };
}

describe("AuthProvider concurrent session verification", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    broadcastState.listeners = [];
    clearWorkspace();
  });

  it("uses one verification for concurrent broadcasts", async () => {
    const pending = deferredVerification();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockReturnValueOnce(pending.promise);

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    act(() => {
      receiveSessionEnd();
      receiveSessionEnd();
      receiveSessionEnd();
    });

    // Initial authentication + one cross-tab verification.
    expect(authService.getCurrentUser).toHaveBeenCalledTimes(2);

    await act(async () => {
      pending.reject(unauthorized());
      await pending.promise.catch(() => undefined);
    });

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    });

    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("allows new verification after a newer login", async () => {
    const oldVerification = deferredVerification();
    const newVerification = deferredVerification();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockReturnValueOnce(oldVerification.promise)
      .mockReturnValueOnce(newVerification.promise);

    vi.mocked(authService.login).mockResolvedValue(mockUser);

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    act(() => {
      receiveSessionEnd();
    });

    await userEvent.click(screen.getByRole("button", { name: "Login" }));

    await waitFor(() => {
      expect(authService.login).toHaveBeenCalledOnce();
    });

    act(() => {
      receiveSessionEnd();
      receiveSessionEnd();
    });

    // Initial check + old verification + new verification.
    expect(authService.getCurrentUser).toHaveBeenCalledTimes(3);

    await act(async () => {
      oldVerification.reject(unauthorized());
      await oldVerification.promise.catch(() => undefined);
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent(
      "authenticated",
    );

    await act(async () => {
      newVerification.resolve(mockUser);
      await newVerification.promise;
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent(
      "authenticated",
    );

    expect(getWorkspaceId()).toBe(mockUser.workspaces[0].id);
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });

  it("allows retry after an inconclusive network failure", async () => {
    const pending = deferredVerification();

    vi.mocked(authService.getCurrentUser)
      .mockResolvedValueOnce(mockUser)
      .mockReturnValueOnce(pending.promise)
      .mockRejectedValueOnce(unauthorized());

    renderProvider();

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent(
        "authenticated",
      );
    });

    act(() => {
      receiveSessionEnd();
    });

    await act(async () => {
      pending.reject(new Error("Network unavailable"));
      await pending.promise.catch(() => undefined);
    });

    expect(screen.getByTestId("auth-status")).toHaveTextContent(
      "authenticated",
    );

    act(() => {
      receiveSessionEnd();
    });

    await waitFor(() => {
      expect(screen.getByTestId("auth-status")).toHaveTextContent("anonymous");
    });

    expect(authService.getCurrentUser).toHaveBeenCalledTimes(3);
    expect(getWorkspaceId()).toBeNull();
    expect(broadcastSessionEnd).not.toHaveBeenCalled();
  });
});
