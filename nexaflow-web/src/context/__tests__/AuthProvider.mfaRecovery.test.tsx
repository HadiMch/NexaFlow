import { afterEach, describe, expect, it, vi } from "vitest";
import { act, cleanup, renderHook, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import AuthProvider from "../AuthProvider";
import { useAuth } from "../AuthContext";
import { notifySessionExpired } from "../../services/apiSecurity/sessionEvents";

vi.mock("../../hooks/useAuthSession", () => ({
  default: () => ({
    user: null,
    status: "anonymous",
  }),
}));

vi.mock("../../services/apiSecurity/sessionEvents", () => ({
  notifySessionExpired: vi.fn(),
}));

vi.mock("../../components/account/MfaRecoveryCodesDialog", () => ({
  default: ({ codes, onFinish }: {
    codes: readonly string[];
    onFinish: () => void;
  }) => (
    <div>
      {codes.map(code => <p key={code}>{code}</p>)}
      <button onClick={onFinish}>Finish</button>
    </div>
  ),
}));

const codes = Array.from(
  { length: 10 },
  (_, index) => index.toString(16).padStart(32, "A"),
);

describe("MFA recovery-code lifecycle", () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it("preserves codes through session invalidation and clears them on completion", async () => {
    const user = userEvent.setup();
    const { result } = renderHook(() => useAuth(), {
      wrapper: AuthProvider,
    });

    act(() => {
      result.current.presentMfaRecoveryCodes!(codes);
    });

    expect(notifySessionExpired).toHaveBeenCalledOnce();

    for (const code of codes) {
      expect(screen.getByText(code)).toBeInTheDocument();
    }

    await user.click(screen.getByRole("button", { name: "Finish" }));

    for (const code of codes) {
      expect(screen.queryByText(code)).not.toBeInTheDocument();
    }
  });

  it("rejects malformed codes while still invalidating the session", () => {
    const { result } = renderHook(() => useAuth(), {
      wrapper: AuthProvider,
    });

    expect(() => {
      act(() => {
        result.current.presentMfaRecoveryCodes!(["invalid"]);
      });
    }).toThrow();

    expect(notifySessionExpired).toHaveBeenCalledOnce();
    expect(screen.queryByText("invalid")).not.toBeInTheDocument();
  });
});
