import { beforeEach, describe, expect, it, vi } from "vitest";
import api from "../api";
import { accountMfaService } from "../accountMfaService";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

describe("accountMfaService", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it.each([false, true])(
    "forwards disable verification credentials (recovery=%s)",
    async (useRecoveryCode) => {
      vi.mocked(api.post).mockResolvedValue({
        data: undefined,
      } as never);

      const request = {
        password: "TestPassword123!",
        code: useRecoveryCode ? "A".repeat(32) : "123456",
        useRecoveryCode,
      };

      await accountMfaService.disable(request);

      expect(api.post).toHaveBeenCalledExactlyOnceWith(
        "/account/mfa/disable",
        request,
      );
    },
  );

  it("forwards recovery-code regeneration credentials", async () => {
    const recoveryCodes = Array.from(
      { length: 10 },
      (_, index) => index.toString(16).padStart(32, "A"),
    );

    vi.mocked(api.post).mockResolvedValue({
      data: { recoveryCodes },
    } as never);

    const request = {
      password: "TestPassword123!",
      code: "B".repeat(32),
      useRecoveryCode: true,
    };

    await expect(
      accountMfaService.regenerateRecoveryCodes(request),
    ).resolves.toEqual({ recoveryCodes });

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      "/account/mfa/recovery-codes/regenerate",
      request,
    );
  });
});
