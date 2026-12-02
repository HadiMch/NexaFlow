import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAuth } from "../AuthContext";
import { authService } from "../../services/authService";
import { clearWorkspace } from "../../services/workspaceSelection";

import {
  makeUser,
  wrapper,
} from "./ownershipRefreshTestUtils";

vi.mock("../../services/authService", () => ({
  authService: {
    getCurrentUser: vi.fn(),
    login: vi.fn(),
    logout: vi.fn(),
  },
}));

vi.mock("../../services/sessionBroadcast", () => ({
  broadcastSessionEnd: vi.fn(),
  subscribeToSessionBroadcast: vi.fn(() => () => {}),
}));

describe("ownership refresh identity protection", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    clearWorkspace();
  });

  it.each(["account", "session"])(
    "rejects a different %s identity",
    async (scenario) => {
      const original = makeUser("Member");

      const changed = {
        ...makeUser("Owner"),
        id: scenario === "account"
          ? "different-user" : original.id,

        sessionId: scenario === "session"
          ? "22222222222222222222222222222222"
          : original.sessionId,
      };

      vi.mocked(authService.getCurrentUser)
        .mockResolvedValueOnce(original)
        .mockResolvedValueOnce(changed);

      const { result } = renderHook(() => useAuth(), { wrapper });

      await waitFor(() =>
        expect(result.current.status).toBe("authenticated"),
      );

      await act(async () => {
        await expect(
          result.current.refreshSession({ preserveView: true }),
        ).rejects.toThrow("Unable to synchronize authentication.");
      });

      expect(result.current.user).toEqual(original);
      expect(result.current.user?.workspaces[0].role).toBe("Member");
    },
  );
});
