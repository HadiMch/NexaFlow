import { beforeEach, describe, expect, it, vi } from "vitest";

import api from "../api";
import { passwordRecoveryService } from "../passwordRecoveryService";

vi.mock("../api", () => ({
  default: {
    post: vi.fn(),
  },
}));

const verification = {
  requestId: "27e40bd7-36d1-48b7-9fb4-808bc85d2c01",
  token: "synthetic-verification-token",
};

const credentials = {
  ...verification,
  newPassword: "  ExactSecurePassword!2026  ",
  confirmNewPassword: "  ExactSecurePassword!2026  ",
};

describe("Password recovery confirmation service", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("confirms using only the permitted fields", async () => {
    const response = {
      message: "Password reset successfully.",
      requiresReauthentication: true,
    };

    vi.mocked(api.post).mockResolvedValue({ data: response });

    const request = {
      ...credentials,
      userId: "unauthorized-user",
      email: "unrelated@example.com",
      role: "Admin",
    };

    await expect(
      passwordRecoveryService.confirmPasswordReset(request),
    ).resolves.toEqual(response);

    expect(api.post).toHaveBeenCalledExactlyOnceWith(
      "/account/password-reset/confirm",
      credentials,
      { signal: undefined },
    );
  });

  it("preserves passwords and verification credentials exactly", async () => {
    vi.mocked(api.post).mockResolvedValue({ data: {} });

    await passwordRecoveryService.confirmPasswordReset(credentials);

    expect(api.post).toHaveBeenCalledWith(
      "/account/password-reset/confirm",
      credentials,
      { signal: undefined },
    );
  });

  it("forwards confirmation cancellation", async () => {
    const controller = new AbortController();

    vi.mocked(api.post).mockResolvedValue({ data: {} });

    await passwordRecoveryService.confirmPasswordReset(
      credentials,
      controller.signal,
    );

    expect(api.post).toHaveBeenCalledWith(
      "/account/password-reset/confirm",
      credentials,
      { signal: controller.signal },
    );
  });

  it("does not retry a rejected confirmation", async () => {
    const error = new Error("Confirmation rejected");

    vi.mocked(api.post).mockRejectedValue(error);

    await expect(
      passwordRecoveryService.confirmPasswordReset(credentials),
    ).rejects.toBe(error);

    expect(api.post).toHaveBeenCalledOnce();
  });
});
